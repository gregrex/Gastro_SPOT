// ConnProbe - NADZOR30 2026-12-20T20:20 (narzedzie tury, poza produktem).
// Mierzy jednoczesne polaczenia wobec dzialajacego procesu Kestrel (realny produkt,
// srodowisko Testing, izolowana baza): otwiera N "holderow" - obwody Blazor
// (negotiate + WebSocket, trzymane otwarte), potem wysyla zadanie N+1 (probe)
// i odnotowuje fakt: status / brak odpowiedzi / zamkniecie polaczenia.
// Po zamknieciu holderow wysyla zadanie POSTCLOSE (kontrola powrotu do pracy).
// Nie zmienia zachowania produktu; tylko lokalny port 127.0.0.1.
using System.Net.WebSockets;
using System.Text;
using System.Text.Json;

if (args.Length < 4)
{
    Console.Error.WriteLine("Uzycie: ConnProbe <port> <holders> <probePath> <timeoutSec>");
    return 2;
}

var port = int.Parse(args[0]);
var holders = int.Parse(args[1]);
var probePath = args[2];
var timeoutSec = int.Parse(args[3]);
var baseUrl = "http://127.0.0.1:" + port;

// Wspolny klient tylko dla negotiate (jedno pulowane polaczenie). BASELINE, PROBE
// i POSTCLOSE uzywaja swiezych klientow (swiezy SocketsHttpHandler), wiec kazde
// to NOWE polaczenie TCP - test prawdziwej "N+1-giej polaczenia", bez reuse puli.
using var http = new HttpClient { Timeout = System.Threading.Timeout.InfiniteTimeSpan };

// 0. Bazowa kontrola typowego zadania przed obciazeniem.
{
    using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(15));
    try
    {
        using var baselineHttp = new HttpClient { Timeout = System.Threading.Timeout.InfiniteTimeSpan };
        using var baseline = await baselineHttp.GetAsync(baseUrl + probePath, cts.Token);
        Console.WriteLine("BASELINE GET " + probePath + " -> " + (int)baseline.StatusCode);
    }
    catch (Exception ex)
    {
        Console.WriteLine("BASELINE GET " + probePath + " -> BLAD: " + ex.GetType().Name + ": " + ex.Message);
        return 1;
    }
}

// Wykrycie sciezki huba Blazor (produkt uzywa UsePathBase("/app")).
var hubBase = "/_blazor";
{
    using var detectCts = new CancellationTokenSource(TimeSpan.FromSeconds(10));
    try
    {
        using var detect = await http.PostAsync(
            baseUrl + hubBase + "/negotiate?negotiateVersion=1",
            new StringContent("", Encoding.UTF8, "application/json"),
            detectCts.Token);
        if (!detect.IsSuccessStatusCode)
        {
            hubBase = "/app/_blazor";
        }
    }
    catch
    {
        hubBase = "/app/_blazor";
    }
}

Console.WriteLine("HUB base: " + hubBase);

// 1. Holderzy - obwody Blazor trzymane otwarte (zadanie WebSocket w locie
// przez caly potok, w tym przez warstwe limitow).
var sockets = new List<ClientWebSocket>();
for (var i = 1; i <= holders; i++)
{
    try
    {
        using var negCts = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        using var negResp = await http.PostAsync(
            baseUrl + hubBase + "/negotiate?negotiateVersion=1",
            new StringContent("", Encoding.UTF8, "application/json"),
            negCts.Token);
        if (!negResp.IsSuccessStatusCode)
        {
            Console.WriteLine("HOLDER " + i + " -> negotiate failed: " + (int)negResp.StatusCode);
            continue;
        }

        var json = await negResp.Content.ReadAsStringAsync(negCts.Token);
        string? token = null;
        using (var doc = JsonDocument.Parse(json))
        {
            if (doc.RootElement.TryGetProperty("connectionToken", out var tokenElement))
            {
                token = tokenElement.GetString();
            }
        }

        if (string.IsNullOrEmpty(token))
        {
            Console.WriteLine("HOLDER " + i + " -> brak connectionToken w odpowiedzi negotiate");
            continue;
        }

        var ws = new ClientWebSocket();
        ws.Options.AddSubProtocol("aspnet-signalr-1.0");
        ws.Options.KeepAliveInterval = TimeSpan.FromSeconds(20);
        using var connCts = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        await ws.ConnectAsync(
            new Uri("ws://127.0.0.1:" + port + hubBase + "?id=" + Uri.EscapeDataString(token)),
            connCts.Token);
        sockets.Add(ws);
        if (i % 10 == 0 || i == holders)
        {
            Console.WriteLine("HOLDER " + i + "/" + holders + " -> WebSocket: " + ws.State + " (otwarte: " + sockets.Count + ")");
        }
    }
    catch (Exception ex)
    {
        Console.WriteLine("HOLDER " + i + " -> BLAD: " + ex.GetType().Name + ": " + Trim(ex.Message, 160));
    }
}

Console.WriteLine("HOLDERS held: " + sockets.Count + "/" + holders);

// Chwila na ustabilizowanie sie licznika zadan w locie po stronie serwera.
await Task.Delay(1000);

// 2. Probe - zadanie holder+1 przy wszystkich holderach w locie.
{
    using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(timeoutSec));
    try
    {
        using var probeHttp = new HttpClient { Timeout = System.Threading.Timeout.InfiniteTimeSpan };
        using var probe = await probeHttp.GetAsync(baseUrl + probePath, cts.Token);
        var body = await probe.Content.ReadAsStringAsync(cts.Token);
        var retryAfter = "-";
        if (probe.Headers.TryGetValues("Retry-After", out var values))
        {
            retryAfter = string.Join(",", values);
        }

        Console.WriteLine("PROBE GET " + probePath + " -> " + (int)probe.StatusCode
            + "; Retry-After: " + retryAfter
            + "; body: " + Trim(body, 140));
    }
    catch (Exception ex)
    {
        Console.WriteLine("PROBE GET " + probePath + " -> BRAK ODPOWIEDZI w " + timeoutSec + " s: "
            + ex.GetType().Name + ": " + Trim(ex.Message, 200));
    }
}

// 3. Zamkniecie holderow i kontrola powrotu typowym zadaniem.
foreach (var ws in sockets)
{
    try
    {
        ws.Abort();
    }
    catch
    {
        // Best effort - zalezy nam na zamknieciu polaczen.
    }
}

sockets.Clear();
await Task.Delay(2000);

{
    using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(15));
    try
    {
        using var postCloseHttp = new HttpClient { Timeout = System.Threading.Timeout.InfiniteTimeSpan };
        using var postClose = await postCloseHttp.GetAsync(baseUrl + probePath, cts.Token);
        Console.WriteLine("POSTCLOSE GET " + probePath + " -> " + (int)postClose.StatusCode);
    }
    catch (Exception ex)
    {
        Console.WriteLine("POSTCLOSE GET " + probePath + " -> BLAD: " + ex.GetType().Name + ": " + Trim(ex.Message, 160));
    }
}

return 0;

static string Trim(string value, int max) => value.Length <= max ? value : value.Substring(0, max) + "...";
