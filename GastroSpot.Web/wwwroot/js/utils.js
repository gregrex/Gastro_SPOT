// Signal that the Blazor Interactive Server circuit has connected and the first
// interactive render is complete. Called from MainLayout.OnAfterRenderAsync.
window.setBlazorReady = function() { window.__blazorReady = true; };

// Inicjalizacja trybu ciemnego/jasnego na podstawie preferencji zapisanej w localStorage.
// Wywołane przy starcie przed hydracją Blazora, aby uniknąć migotania ekranu.
(function() {
    var darkMode = localStorage.getItem('gs_darkMode');
    // Domyślnie tryb ciemny (zgodnie z domyślną wartością ustawień)
    var isDark = darkMode === null ? true : darkMode === 'true';
    document.documentElement.setAttribute('data-theme', isDark ? 'dark' : 'light');
})();

// Pobiera plik binarny zakodowany w base64.
// Parametry: fileName — nazwa pliku do pobrania,
//            base64   — zawartość zakodowana w base64 (z Convert.ToBase64String),
//            mimeType — typ MIME (np. "text/csv", "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet")
window.downloadFile = function(fileName, base64, mimeType) {
    // Dekoduj base64 → bajty binarne
    const byteChars   = atob(base64);
    const byteNumbers = new Uint8Array(byteChars.length);
    for (let i = 0; i < byteChars.length; i++) {
        byteNumbers[i] = byteChars.charCodeAt(i);
    }
    const blob = new Blob([byteNumbers], { type: mimeType });
    const url  = URL.createObjectURL(blob);
    const a    = document.createElement('a');
    a.href     = url;
    a.download = fileName;
    document.body.appendChild(a);
    a.click();
    document.body.removeChild(a);
    URL.revokeObjectURL(url);
};
