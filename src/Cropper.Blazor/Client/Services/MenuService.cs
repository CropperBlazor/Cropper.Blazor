using Cropper.Blazor.Client.Models;

namespace Cropper.Blazor.Client.Services
{
    public interface IMenuService
    {
        //Menu sections
        IEnumerable<DocsLink> DocsLinkExamples { get; }
        IEnumerable<DocsLink> DocsLinkApi { get; }
    }

    /// <summary>
    /// The aim of this class is to add new items to NavMenu
    /// </summary>
    public class MenuService : IMenuService
    {
        private static readonly IReadOnlyList<DocsLink> Examples =
        [
            new() {Title = "Basic Usage", Href = "examples/cropperusage"},
            new() {Title = "View Modes", Href = "examples/viewmodes"},
            new() {Title = "Preview", Href = "examples/preview"},
            new() {Title = "Crop Box Dimensions", Href = "examples/dimensions"},
            new() {Title = "Aspect Ratio", Href = "examples/aspectratio"},
            new() {Title = "Zooming", Href = "examples/zooming"},
            new() {Title = "Cropping", Href = "examples/cropping"},
            new() {Title = "Replacing", Href = "examples/replacing"},
            new() {Title = "Rebuild cropper", Href = "examples/rebuild"},
            new() {Title = "Elements", Href = "examples/elements"},
            new() {Title = "Multi-Selection", Href = "examples/multiselection"},
            new() {Title = "Transforms & Commands", Href = "examples/transforms"},
            new() {Title = "Events & Multi-Instance", Href = "examples/events"}
        ];

        /// <summary>
        /// Examples menu links
        /// </summary>
        public IEnumerable<DocsLink> DocsLinkExamples => Examples;

        public IEnumerable<DocsLink> DocsLinkApi => ApiDocsCatalog.NavigationLinks;
    }
}
