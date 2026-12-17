using Microsoft.JSInterop;
using Shared;

namespace IPFront.Service
{
    /// <summary>Applies the user's theme preference to the page (see wwwroot/js/theme.js).</summary>
    public class ThemeService
    {
        private readonly IJSRuntime js;

        public ThemeService(IJSRuntime _js)
        {
            js = _js;
        }

        /// <summary>Applies the preference and remembers it on this device.</summary>
        public ValueTask ApplyAsync(Theme theme) => InvokeAsync("unilabTheme.set", theme);

        /// <summary>Applies the preference without remembering it (live preview).</summary>
        public ValueTask PreviewAsync(Theme theme) => InvokeAsync("unilabTheme.preview", theme);

        /// <summary>Re-applies the remembered preference, undoing an unsaved preview.</summary>
        public async ValueTask RestoreAsync()
        {
            try
            {
                await js.InvokeAsync<string>("unilabTheme.restore");
            }
            catch (JSException)
            {
                // theme.js not loaded: nothing to restore.
            }
        }

        private async ValueTask InvokeAsync(string identifier, Theme theme)
        {
            try
            {
                await js.InvokeAsync<string>(identifier, theme.ToString());
            }
            catch (JSException)
            {
                // theme.js not loaded: keep the default theme rather than breaking the page.
            }
        }
    }
}
