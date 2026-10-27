using KontaktParser.Models;
using Microsoft.Playwright;

namespace KontaktParser.Helpers;

public static class ScrapHelper
{
    public static async Task<int> FindMaxPage(string categoryUrl, IPage page)
    {
        await page.GotoAsync(categoryUrl, new PageGotoOptions { WaitUntil = WaitUntilState.DOMContentLoaded, Timeout = 30000 });
        var pageTags = await page.QuerySelectorAllAsync("a.pagination__item");

        var maxPage = 1;

        foreach (var tag in pageTags)
        {
            var tagText = await tag.InnerTextAsync();

            if (int.TryParse(tagText, out var pageNum))
            {
                maxPage = Math.Max(maxPage, pageNum);
            }
        }

        return maxPage;
    }

    public static decimal ParsePrice(string priceText)
    {
        if (string.IsNullOrWhiteSpace(priceText))
            return 0m;

        var cleanString = new string([.. priceText.Where(c => char.IsDigit(c) || c == '.' || c == ',')]);

        if (decimal.TryParse(cleanString.Replace(',', '.'), System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out var result))
        {
            return result;
        }

        return 0m;
    }

    public static string CategotyMapper(ProductCategory category) => category switch
    {
        ProductCategory.Smartphones => "Smartphones",
        ProductCategory.Tablets => "Tablets",
        ProductCategory.Laptops => "Laptops",
        ProductCategory.TwsEarphones => "TwsEarphones",
        ProductCategory.CombiSystems => "CombiSystems",
        ProductCategory.Televisions => "Televisions",
        ProductCategory.RobotVacuums => "RobotVacuums",
        ProductCategory.WashingMachines => "WashingMachines",
        ProductCategory.Refrigerators => "Refrigerators",
        ProductCategory.BuiltInHobs => "BuiltInHobs",
        ProductCategory.CoffeeMakers => "CoffeeMakers",
        ProductCategory.Fryers => "Fryers",
        _ => throw new NotImplementedException(),
    };
}
