using Agility.NET.FetchAPI.Models;        
using Agility.NET.FetchAPI.Models.API;     
using Agility.NET.FetchAPI.Models.Data;
using Agility.NET.FetchAPI.Services;        
using Agility.NET.Starter.Models;           
using Microsoft.AspNetCore.Mvc;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System.Threading.Tasks;

namespace Agility.NET.Starter.ViewComponents.Shared
{
    public class HeroBannerViewComponent : ViewComponent
    {
        private readonly FetchApiService _fetch;

        public HeroBannerViewComponent(FetchApiService fetchApiService)
        {
            _fetch = fetchApiService;
        }

        public async Task<IViewComponentResult> InvokeAsync(ModuleModel moduleModel)
        {
            if (moduleModel == null)
                return Content("HeroBanner: moduleModel is null (wrong DefinitionName or VC not invoked).");

            if (string.IsNullOrWhiteSpace(moduleModel.Module))
                return Content("HeroBanner: Module is empty (AgilityPage didn’t pass item JSON).");

            
            JObject item;
            try { item = JObject.Parse(moduleModel.Module); }
            catch { return Content("HeroBanner: Module is not valid JSON."); }

            // 1) Try inline fields
            JObject fields =
                item["Fields"] as JObject ??                 
                item["fields"] as JObject ??                 
                item.SelectToken("Parameters") as JObject ?? 
                item.SelectToken("Settings") as JObject;     

            // 2) If no inline fields, look for a contentID and fetch the item
            if (fields == null)
            {
                int? contentId =
                    item.Value<int?>("contentID") ??
                    item.Value<int?>("contentid") ??
                    item.SelectToken("Item.contentID")?.Value<int?>() ??
                    item.SelectToken("Item.contentid")?.Value<int?>() ??
                    item.SelectToken("Properties.ContentID")?.Value<int?>() ??
                    item.SelectToken("Properties.contentID")?.Value<int?>() ??
                    item.SelectToken("ContentID")?.Value<int?>();

                if (contentId.HasValue)
                {
                    
                    bool isPreview =
                        HttpContext.Request.Headers.TryGetValue("Agility-Mode", out var mode) &&
                        mode.ToString().ToLowerInvariant() == "preview";

                    var getItem = new GetItemParameters
                    {
                        ContentId = contentId.Value,
                        Locale = moduleModel.Locale,
                        ContentLinkDepth = 2,
                        ExpandAllContentLinks = true,
                        IsPreview = isPreview
                    };

                   
                    var fetched = await _fetch.GetContentItem(getItem);

                    if (fetched != null)
                    {
                      
                        string json =
                            fetched as string
                            ?? JsonConvert.SerializeObject(fetched); 

                        JToken fetchedToken;
                        try { fetchedToken = JToken.Parse(json); }
                        catch { return Content("HeroBanner: fetched content item is not valid JSON."); }

                        fields = (fetchedToken["fields"] as JObject) ?? (fetchedToken["Fields"] as JObject);
                    }
                }
            }

            if (fields == null)
            {
                // Uncomment to inspect the exact shape you’re receiving:
                // System.Diagnostics.Debug.WriteLine("=== MODULE ITEM JSON ===\n" + item.ToString());
                return Content("HeroBanner: no fields found, and unable to fetch via contentID. " +
                               "Ensure inline fields exist or the linked content item is valid/published.");
            }

            var vm = new HeroBannerModel
            {
                Title = fields.Value<string>("title") ?? "",
                Subtitle = fields.Value<string>("subtitle") ?? "",
                DescriptionHtml = fields.Value<string>("description") ?? "",
                ImageUrl = fields.SelectToken("image.url")?.ToString() ?? "",
                ImageAlt = fields.SelectToken("image.label")?.ToString() ?? "",
                CtaLabel = fields.Value<string>("cTALabel") ?? "",
                CtaHref = fields.SelectToken("cTAUrl.href")?.ToString() ?? "",
                CtaTarget = fields.SelectToken("cTAUrl.target")?.ToString() ?? "_self"
            };

            return View(vm);
        }
    }
}
