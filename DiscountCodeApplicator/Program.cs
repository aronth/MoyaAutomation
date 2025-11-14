using DiscountCodeApplicator;
using DotNetEnv;

// Console Settings
Console.OutputEncoding = System.Text.Encoding.UTF8;
Env.Load();

// Loader settings

var phoneNumberExcelFileLocation = "C:\\Users\\Aron\\Desktop\\ma-phonenumbers.xlsx";

// Moya Settings

var moyaUsername = Environment.GetEnvironmentVariable("MOYA_USERNAME")!;
var moyaPassword = Environment.GetEnvironmentVariable("MOYA_PASSWORD")!;

if (string.IsNullOrEmpty(moyaUsername) || string.IsNullOrEmpty(moyaPassword))
{
    Console.WriteLine("Please enter your username and password into the env variables");
    return;
}

Console.WriteLine($"Moya notandi fundinn: {moyaUsername}");

Console.WriteLine("Hleð notendum...");
var userLoader = new ExcelLoader(phoneNumberExcelFileLocation);
var userRows = await userLoader.Load();
var userRowRecords = userRows.ToList();

Console.WriteLine($"Fjöldi notenda hlaðinn: {userRowRecords.Count()}");

var moyaUrl = Environment.GetEnvironmentVariable("MOYA_URL")!;

Console.WriteLine("Ræsi vafra");

var browser = new BrowserAutomation(moyaUrl, moyaUsername, moyaPassword);
await browser.OpenBrowserAndLogin();

var result = new ProcessResult();

foreach (var row in userRowRecords.Skip(135))
{
    Console.WriteLine($"----==== {row.Name}");
    var userExists = await browser.LookupUser(row);
    if (!userExists) {
        await browser.CreateUser(row);
        result.UsersCreated++;
        Console.WriteLine($"Notandi stofnaður");
    }
    else
    {
        var user = await browser.GetUser();
        if (user is null)
        {
            //Console.WriteLine("Enginn notandi fenginn");
            continue;
        }
        Console.WriteLine($"Notandi: ({user.Id}){user.Name}");
        if(user.PhoneNumber != row.PhoneNumber)
            Console.WriteLine($"Símanúmer stemma ekki");
        else
        {
            if (!string.IsNullOrEmpty(user.CouponName) && user.CouponName == "Huginn MA")
            {
                Console.WriteLine("Notandi þegar tilbúinn");
                result.AlreadySet++;
                continue;
            }
            await browser.EditUser(user, row);
            result.UsersUpdated++;
            Console.WriteLine($"Notanda breytt");
        }
    }
    
    await Task.Delay(int.Parse(Environment.GetEnvironmentVariable("USER_LOOP_DELAY")!));
    await browser.NavigateToUsersPage();
}

Console.WriteLine("========= Niðurstöður ============");
Console.WriteLine($"Notendur stofnaðir: {result.UsersCreated}");
Console.WriteLine($"Notendum breytt: {result.UsersUpdated}");
Console.WriteLine($"Þegar klárir: {result.AlreadySet}");
Console.WriteLine($"Niðurstaða: {result.RowsAffected}");
Console.WriteLine("(Niðurstaða + Þegar klárir) á að vera jafnt og úrtak listanns sem á að vera yfirfarið.");

public class ProcessResult
{
    public int UsersCreated { get; set; }
    public int UsersUpdated { get; set; }
    public int AlreadySet { get; set; }
    public int RowsAffected => UsersCreated + UsersUpdated;
}