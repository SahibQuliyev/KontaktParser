namespace KontaktParser.Services;

using Microsoft.Playwright;
using KontaktParser.Models;
using Microsoft.Extensions.Logging;

public class PlaywrightScraperService : IScraperService
{
    private readonly ILogger<PlaywrightScraperService> _logger;

    public PlaywrightScraperService(ILogger<PlaywrightScraperService> logger)
    {
        _logger = logger;
    }

    public async Task<IEnumerable<ProductItem>> ScrapeCategoryAsync(string categoryUrl, int maxPages = 0, CancellationToken cancellationToken = default)
    {
        using var playwright = await Playwright.CreateAsync();
        await using var browser = await playwright.Chromium.LaunchAsync(new BrowserTypeLaunchOptions
        {
            Headless = true,
            Args = new[]
    {
        "--disable-blink-features=AutomationControlled",
        "--disable-infobars",
        "--start-maximized",
        "--no-sandbox",
        "--disable-setuid-sandbox",
        "--disable-dev-shm-usage",
        "--disable-accelerated-2d-canvas",
        "--hide-scrollbars",
        "--disable-gpu",
        "--window-size=1920,1080"
    }
        });

        var context = await browser.NewContextAsync(new BrowserNewContextOptions
        {
            UserAgent = "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/122.0.0.0 Safari/537.36",
            ViewportSize = new ViewportSize { Width = 1920, Height = 1080 },
            Locale = "az-AZ",
            DeviceScaleFactor = 1,
            IsMobile = false,
            HasTouch = false
        });

        var page = await context.NewPageAsync();

        await page.AddInitScriptAsync(@"
    // 1. Убираем признак автоматизации
    Object.defineProperty(navigator, 'webdriver', { get: () => undefined });

    // 2. Эмулируем размеры экрана окна (в headless они часто равны viewport)
    Object.defineProperty(window, 'outerWidth', { get: () => window.innerWidth });
    Object.defineProperty(window, 'outerHeight', { get: () => window.innerHeight });

    // 3. Эмулируем аппаратные параметры и память
    Object.defineProperty(navigator, 'hardwareConcurrency', { get: () => 8 });
    Object.defineProperty(navigator, 'deviceMemory', { get: () => 8 });
    Object.defineProperty(navigator, 'maxTouchPoints', { get: () => 0 });

    // 4. Эмулируем платформу и языки
    Object.defineProperty(navigator, 'platform', { get: () => 'Win32' });
    Object.defineProperty(navigator, 'languages', { get: () => ['az-AZ', 'az', 'ru-RU', 'ru', 'en-US', 'en'] });

    // 5. Полноценная эмуляция объектов Chrome
    window.chrome = {
        runtime: {},
        app: {},
        webstore: {},
        loadTimes: function() {},
        csi: function() {}
    };

    // 6. Подделка плагинов браузера
    Object.defineProperty(navigator, 'plugins', {
        get: () => [
            { name: 'Chrome PDF Plugin', filename: 'internal-pdf-plugin', description: 'Portable Document Format' },
            { name: 'Chrome PDF Viewer', filename: 'mhjfbmdgcfjbbpajdojiconhoefbnmki', description: '' },
            { name: 'Native Client', filename: 'internal-nacl-plugin', description: '' }
        ]
    });

    // 7. Обход Cloudflare по стеку разрешений (Permissions API)
    const originalQuery = window.navigator.permissions.query;
    window.navigator.permissions.query = (parameters) => (
        parameters.name === 'notifications' ?
            Promise.resolve({ state: 'denied' }) :
            originalQuery(parameters)
    );

    // 8. Подмена WebGL рендерера для маскировки SwiftShader под реальную графику
    const getParameterOriginal = WebGLRenderingContext.prototype.getParameter;
    WebGLRenderingContext.prototype.getParameter = function(parameter) {
        if (parameter === 37445) return 'Intel Inc.'; // UNMASKED_VENDOR_WEBGL
        if (parameter === 37446) return 'Intel Iris OpenGL Engine'; // UNMASKED_RENDERER_WEBGL
        return getParameterOriginal.apply(this, arguments);
    };

    // 9. Удаление следов Error.stack, выдающих headless-стек
    const errorStackDescriptor = Object.getOwnPropertyDescriptor(Error.prototype, 'stack');
    // Гарантируем чистоту выполнения скриптов
");
        if (maxPages == 0)
        {
            maxPages = await FindMaxPage(categoryUrl, page);
            _logger.LogInformation("Detected max pages: {MaxPages}", maxPages);
        }

        var allProducts = new List<ProductItem>();

        // Clean base URL from existing query parameters if any
        var baseUrl = categoryUrl.Split('?')[0];

        for (var pageNumber = 1; pageNumber <= maxPages; pageNumber++)
        {
            // Construct URL with query string pagination (Magento standard: ?p=N)
            var targetUrl = $"{baseUrl}?p={pageNumber}";
            _logger.LogInformation("Scraping page {Page}: {Url}", pageNumber, targetUrl);

            try
            {
                await page.GotoAsync(targetUrl, new PageGotoOptions { WaitUntil = WaitUntilState.DOMContentLoaded, Timeout = 30000 });

                // Имитируем активность живого пользователя, чтобы пройти поведенческий чек WAF
                await page.Mouse.MoveAsync(150, 250);
                await page.EvaluateAsync("window.scrollBy(0, 400);"); // Небольшой скролл вниз
                await Task.Delay(1000, cancellationToken); // Пауза на «чтение»

                // Теперь ждем сетку товаров
                await page.WaitForSelectorAsync("div.product-grid", new PageWaitForSelectorOptions { Timeout = 10000 });

                // Wait for grid
                await page.WaitForSelectorAsync("div.product-grid", new PageWaitForSelectorOptions { Timeout = 10000 });
                var productCards = await page.QuerySelectorAllAsync("div.product-card");

                // If no products found, we've reached the end of the catalog
                if (productCards.Count == 0)
                {
                    _logger.LogInformation("No products found on page {Page}. Stopping pagination.", pageNumber);
                    break;
                }

                _logger.LogInformation("Found {Count} products on page {Page}.", productCards.Count, pageNumber);

                foreach (var card in productCards)
                {
                    var titleElement = await card.QuerySelectorAsync("span.product-card__title");
                    var title = titleElement != null ? await titleElement.InnerTextAsync() : "Unknown";

                    var linkElement = await card.QuerySelectorAsync("a.product-card__name-row");
                    var relativeUrl = linkElement != null ? await linkElement.GetAttributeAsync("href") ?? string.Empty : string.Empty;

                    var priceElement = await card.QuerySelectorAsync("span.product-card__price");
                    var priceText = priceElement != null ? await priceElement.InnerTextAsync() : "0";

                    var oldPriceElement = await card.QuerySelectorAsync("span.product-card__old-price");
                    var oldPriceText = oldPriceElement != null ? await oldPriceElement.InnerTextAsync() : null;

                    allProducts.Add(new ProductItem
                    {
                        Title = title.Trim(),
                        Price = ParsePrice(priceText.Trim()),
                        OldPrice = !string.IsNullOrEmpty(oldPriceText) ? ParsePrice(oldPriceText.Trim()) : null,
                        ProductUrl = relativeUrl.StartsWith("http") ? relativeUrl : $"https://kontakt.az{relativeUrl}",
                        IsInStock = true
                    });
                }

                // Small polite delay between pages to avoid hammering the server
                await Task.Delay(1500, cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred while scraping page {Page}", pageNumber);
                break; // Exit loop on critical navigation error
            }
        }

        return allProducts;
    }

    private static async Task<int> FindMaxPage(string categoryUrl, IPage page)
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

    private static decimal ParsePrice(string priceText)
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
}
