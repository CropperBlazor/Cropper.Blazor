namespace Cropper.Blazor.Client.Components.Docs
{
    public class NavigationFooterLink
    {
        public string Name { get; set; } = string.Empty;

        public string Link { get; set; } = string.Empty;

        public NavigationFooterLink()
        {

        }

        public NavigationFooterLink(string name, string link)
        {
            Name = name;
            Link = link;
        }
    }
}
