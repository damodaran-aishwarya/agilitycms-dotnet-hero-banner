namespace Agility.NET.Starter.Models
{
    public class HeroBannerModel
    {
        public string Title { get; set; } = "";
        public string? Subtitle { get; set; }
     
        public string? DescriptionHtml { get; set; }

        public string? ImageUrl { get; set; }
        public string? ImageAlt { get; set; }

        public string? CtaLabel { get; set; }
        public string? CtaHref { get; set; }
        public string CtaTarget { get; set; } = "_self";
    }
}
