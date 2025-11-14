using Microsoft.Playwright;

namespace DiscountCodeApplicator;

public class BrowserAutomation
{
    private readonly string _baseUrl;
    private readonly string _username;
    private readonly string _password;
    private readonly bool _headless;

    private const string LoginPage = "/moya";
    private const string UsersPage = "/is/moya/pilot/user";
    private const string UserCreatePage = "/is/moya/pilot/user/add";
    private const string UserEditPage = "/is/moya/pilot/user/edit";
    
    private IPage _moyaPage;

    public BrowserAutomation(string baseUrl, string username, string password, bool headless = false)
    {
        _baseUrl = baseUrl;
        _username = username;
        _password = password;
        _headless = headless;
        
    }

    public async Task OpenBrowserAndLogin()
    {
        var playwright = await Playwright.CreateAsync();
        var browser = await playwright.Chromium.LaunchAsync(new BrowserTypeLaunchOptions
        {
            Headless = _headless,
            SlowMo = 200
        });
        
        var context = await browser.NewContextAsync(new BrowserNewContextOptions
        {
            ViewportSize = new ViewportSize { Width = 1400, Height = 900 }
        });
        
        _moyaPage = await context.NewPageAsync();
        
        await Navigate(LoginPage);
        
        await _moyaPage.FillAsync("input[name=auth_username]", _username);
        await _moyaPage.FillAsync("input[name=auth_password]", _password);
        await _moyaPage.ClickAsync("input[type=submit]");
    }

    public async Task NavigateToUsersPage()
    {
        await Navigate(UsersPage);
    }

    public async Task<bool> LookupUser(UserRowRecord user)
    {
        await NavigateToUsersPage();
        
        await _moyaPage.FillAsync("input[name=flt-phone]", user.PhoneNumber);
        await _moyaPage.ClickAsync("button[type=submit]");
        
        var tbody = await _moyaPage.QuerySelectorAsync("tbody");
        if(tbody == null)
            Console.WriteLine("tbody null");
        
        var tbodyContents = await tbody!.InnerHTMLAsync();
        return !string.IsNullOrWhiteSpace(tbodyContents);
    }

    public async Task CreateUser(UserRowRecord user)
    {
        await Navigate(UserCreatePage);
        
        await _moyaPage.FillAsync("input[name=name]", user.Name);
        await _moyaPage.FillAsync("input[name=phone]", user.PhoneNumber);
        await _moyaPage.SelectOptionAsync("select#roleId", ["1"]);
        await _moyaPage.SelectOptionAsync("select#couponId", ["28"]);
        
        await Task.Delay(int.Parse(Environment.GetEnvironmentVariable("CONFIRMATION_DELAY")!));
        
        await _moyaPage.ClickAsync("input[type=submit]");
    }

    public async Task<MoyaUserRecord?> GetUser()
    {
        var elements = await _moyaPage.QuerySelectorAllAsync("tr.altRow1, tr.altRow2");
        if (elements.Count == 0)
        {
            //Console.WriteLine("Nothing found");
            return null;
        }
        var element = elements[0];
        var moyaUser = new MoyaUserRecord(
            Int32.Parse(await ((await element.QuerySelectorAsync("td:nth-child(1)"))!).InnerHTMLAsync()),
            await ((await element.QuerySelectorAsync("td:nth-child(2)"))!).InnerHTMLAsync(),
            await ((await element.QuerySelectorAsync("td:nth-child(3)"))!).InnerHTMLAsync(),
            await ((await element.QuerySelectorAsync("td:nth-child(4)"))!).InnerHTMLAsync()
        );
        
        return moyaUser;
    }

    public async Task EditUser(MoyaUserRecord moyaUser, UserRowRecord user)
    {
        await Navigate(UserEditPage+"/"+moyaUser.Id);
        
        var nameString = await (await _moyaPage.QuerySelectorAsync("input[name=name]"))?.InputValueAsync()!;
        if (string.IsNullOrWhiteSpace(nameString))
        {
            Console.WriteLine("Vantar nafn");
            await _moyaPage.FillAsync("input[name=name]", user.Name);
        }
        
        await _moyaPage.SelectOptionAsync("select#couponId", ["28"]);
        await Task.Delay(int.Parse(Environment.GetEnvironmentVariable("CONFIRMATION_DELAY")!));
        await _moyaPage.ClickAsync("input[type=submit]");
    }

    private async Task Navigate(string page)
    {
        await _moyaPage.GotoAsync($"{_baseUrl}{page}", new PageGotoOptions{WaitUntil = WaitUntilState.NetworkIdle});
    }
}

public record MoyaUserRecord(int Id, string Name, string PhoneNumber, string CouponName);