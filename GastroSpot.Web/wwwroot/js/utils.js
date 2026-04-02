// Signal that the Blazor Interactive Server circuit has connected and the first
// interactive render is complete. Called from MainLayout.OnAfterRenderAsync.
window.setBlazorReady = function() { window.__blazorReady = true; };

window.downloadFile = function(fileName, content, mimeType) {
    const blob = new Blob([content], { type: mimeType });
    const url = URL.createObjectURL(blob);
    const a = document.createElement('a');
    a.href = url;
    a.download = fileName;
    document.body.appendChild(a);
    a.click();
    document.body.removeChild(a);
    URL.revokeObjectURL(url);
};
