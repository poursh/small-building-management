using System.Text.RegularExpressions;

namespace BuildingApp.Tests;

// Every form of the manager is listed as one that a closed month refuses, or as one that it allows
// (docs/design/issue-77/notes.md). A new form needs a line here, and a decision.
public class ManagerFormTests
{
    // Each has tests in ClosedMonthEntryTests, ClosedMonthHolderTests or ClosedMonthOpeningTests.
    private static readonly string[] Locked =
    [
        "AddTenant tenant", "CancelExpense cancel", "CancelPayment cancel", "Correct correction", "Correct undo",
        "CorrectExpense expense", "CorrectPayment payment", "ExpenseDetail bill", "Handover handover",
        "NewExpense expense", "NewPayment payment", "OpeningBalances opening-balances",
    ];

    private static readonly Dictionary<string, string> Allowed = new()
    {
        ["AddOwner owner"] = "no month is closed while a unit has no owner",
        ["Backup backup"] = "changes nothing",
        ["Categories new-category"] = "an added category has no entry",
        ["CloseMonth close"] = "closes the next month",
        ["EditPerson edit-person"] = "a name or number, no amount",
        ["ExpenseDetail paid"] = "moves only the fund of today",
        ["NewUnit new-unit"] = "a new unit has no share of a closed month",
        ["PaymentInstructions payment-instructions"] = "a text",
        ["RenameCategory rename-category"] = "a name",
        ["ReopenMonth reopen"] = "opens the last closed month",
        ["SetPassword set-password"] = "a password",
        ["UnitDetail unit-number"] = "a name",
        ["UnitDetail unit-occupancy"] = "no amount",
        ["UnitDetail unit-weight"] = "shares are stored with their weight",
    };

    [Fact]
    public void Every_form_is_listed_as_locked_or_allowed()
    {
        var pages = Path.Combine(RepositoryFolder.Root, "src", "BuildingApp", "Components", "Pages", "Manager");
        var forms = new List<string>();
        foreach (var file in Directory.GetFiles(pages, "*.razor", SearchOption.AllDirectories))
        {
            var html = File.ReadAllText(file);
            foreach (Match form in Regex.Matches(html, "<form\\b[^>]*?method=\"post\".*?>", RegexOptions.Singleline))
            {
                var name = Regex.Match(form.Value, "@formname=\"([^\"]+)\"").Groups[1].Value;
                Assert.True(name.Length > 0, $"{Path.GetFileName(file)} has a form without a name");
                // The form of a stale confirmation has the name of the one it stands for.
                if (name != "@staleForm")
                {
                    forms.Add($"{Path.GetFileNameWithoutExtension(file)} {name}");
                }
            }
        }

        Assert.Empty(Locked.Intersect(Allowed.Keys));
        Assert.Equal(Locked.Concat(Allowed.Keys).Order(StringComparer.Ordinal), forms.Distinct().Order(StringComparer.Ordinal));
    }

    // A form in a shared part would not be found above.
    [Fact]
    public void No_shared_part_has_a_form_of_its_own()
    {
        var shared = Path.Combine(RepositoryFolder.Root, "src", "BuildingApp", "Components", "Shared");

        Assert.All(Directory.GetFiles(shared, "*.razor"), file => Assert.DoesNotContain("<form", File.ReadAllText(file)));
    }
}
