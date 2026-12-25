using System.Windows.Forms;

namespace SanaPass_EBAAMS.Helpers
{
    public static class NavigationButtonHelper
    {
        public static void HighlightButton(
            Button[] navigationButtons,
            Button activeButton)
        {
            if (navigationButtons == null)
            {
                return;
            }

            Theme.Highlight(navigationButtons, activeButton);
        }
    }
}