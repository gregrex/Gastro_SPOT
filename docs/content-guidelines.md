# Wytyczne treści i grafik

Komunikacja GastroSpot ma być konkretna: najpierw korzyść dla restauracji, potem funkcja i jedno CTA. Każda grafika powinna wyjaśniać proces lub rezultat, mieć opisowy `alt`, wersję zoptymalizowaną webowo i właściciela aktualizacji.

## Materiały do przygotowania

| Materiał | Cel i miejsce | Format / styl | Prompt roboczy | ALT i akceptacja |
|---|---|---|---|---|
| Hero — przepływ zamówienia | `Home.razor`, sekcja hero; wyjaśnić drogę od zamówienia do realizacji | SVG lub WebP, 1600×900, ciemny minimalizm, akcent niebieski i limonkowy | „Editorial product illustration for a restaurant operations dashboard: order enters, kitchen prepares, team sees status, clean connected flow, dark graphite background, blue and lime accents, no readable text, no logos” | „Schemat przepływu zamówienia w panelu restauracji”; akceptacja: czytelne także bez tekstu i poniżej 150 KB |
| Menu restauracji | sekcja funkcji menu; pokazać porządek i dostępność pozycji | WebP, 1200×800, realistyczne ale nie stockowe zdjęcie/ilustracja | „Top-down modern restaurant menu workspace with categorized dishes, availability markers and clean digital cards, warm food accents, dark interface context, no text” | „Uporządkowane menu restauracji z oznaczeniem dostępności”; akceptacja: kontrast i brak danych fikcyjnych osób |
| Ekran mobilny | landing, blok o pracy poza lokalem | SVG/WebP, mockup 900×1200, prosty device frame, ten sam system kolorów | „Accessible smartphone mockup showing a restaurant order status timeline and a clear next action, dark UI, high contrast, blue and lime accents, no brand text” | „Mobilny widok statusu zamówienia”; akceptacja: brak drobnego tekstu i poprawny focus-safe kontrast |
| Bezpieczeństwo | sekcja zaufania; wyjaśnić role, backup i kontrolę dostępu | SVG, 1200×700, płaska ilustracja techniczna bez kłódek jako jedynego symbolu | „Flat product illustration of restaurant team roles, audit trail and protected backup represented as connected layers, calm professional dark palette, blue highlights, no text” | „Warstwy kontroli dostępu i kopii zapasowych”; akceptacja: grafika wspiera treść i nie obiecuje certyfikacji |

Każdy zaakceptowany asset powinien trafić do `GastroSpot.Web/wwwroot/assets/`, mieć wersję 2× tylko tam, gdzie jest potrzebna, oraz wpis w changelogu. Do czasu dostarczenia materiałów landing korzysta z CSS/HTML, bez ciężkich zewnętrznych trackerów.
