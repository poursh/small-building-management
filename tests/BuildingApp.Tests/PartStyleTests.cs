using System.Text.RegularExpressions;

namespace BuildingApp.Tests;

// The look of the parts: docs/design/issue-73/notes.md. How they look is a matter for the browser; these
// check what it is given.
public class PartStyleTests
{
    private static readonly string Css = Regex.Replace(
        File.ReadAllText(Path.Combine(RepositoryFolder.Root, "src", "BuildingApp", "wwwroot", "app.css")),
        @"/\*.*?\*/", "", RegexOptions.Singleline);

    // The high contrast mode of Windows drops the fills and draws every border in its own colour.
    [Fact]
    public void A_button_has_a_border_only_high_contrast_mode_shows()
    {
        Assert.Contains("border: 1px solid transparent;", Rule(".button"));
    }

    [Theory]
    [InlineData("primary", "color-accent", "color-on-accent")]
    [InlineData("secondary", "color-neutral", "color-text-primary")]
    [InlineData("danger", "color-error-muted", "color-on-error-muted")]
    public void Each_button_kind_has_its_fill(string kind, string fill, string text)
    {
        var rule = Rule($".button.{kind}");
        Assert.Contains($"background: var(--{fill});", rule);
        Assert.Contains($" color: var(--{text});", rule);
        Assert.DoesNotContain("border", rule);
    }

    // A secondary button is grey too; the edge tells them apart.
    [Fact]
    public void A_disabled_button_has_a_dashed_edge()
    {
        Assert.Contains("border: 1px dashed var(--color-border-control);", Rule(".button:disabled"));
    }

    // A phone keeps :hover after a tap.
    [Fact]
    public void Hover_is_for_devices_that_hover_and_not_for_disabled_buttons()
    {
        const string media = @"@media \(hover: hover\)\s*\{(?:[^{}]*\{[^{}]*\})*\s*\}";
        Assert.DoesNotContain(":hover", Regex.Replace(Css, media, ""));

        var hovered = string.Concat(Regex.Matches(Css, media).Select(match => match.Value));
        foreach (var kind in new[] { "primary", "secondary", "danger" })
        {
            Assert.Contains($".button.{kind}:hover:not(:disabled)", hovered);
        }

        Assert.Contains("a.list-row:hover", hovered);
        var changing = Regex.Matches(Css, @"[^{},;]*\.button[^{},;]*:(?:hover|active)[^{},;]*")
            .Select(match => match.Value.Trim()).ToList();
        Assert.All(changing, selector => Assert.EndsWith(":not(:disabled)", selector));
    }

    [Theory]
    [InlineData("primary", "background: var(--color-accent-hover);")]
    [InlineData("secondary", "background: color-mix(in srgb, var(--color-neutral), var(--color-text-primary) 8%);")]
    [InlineData("danger", "background: color-mix(in srgb, var(--color-error-muted), var(--color-text-primary) 8%);")]
    public void Pressing_a_button_changes_only_its_fill(string kind, string fill)
    {
        Assert.Equal(fill, Rule($".button.{kind}:active:not(:disabled)").Trim());
        Assert.Equal(fill, Rule($".button.{kind}:hover:not(:disabled)").Trim());
    }

    [Fact]
    public void The_selected_choice_has_a_ring()
    {
        var selected = Rule(".segments button[aria-pressed=\"true\"]");
        Assert.Contains("border-color: var(--color-text-accent);", selected);
        Assert.Contains("background: var(--color-background-card);", selected);
        Assert.Contains("font-weight: 600;", selected);
        // Every part has the border, so selecting another one moves nothing.
        Assert.Contains("border: 1px solid transparent;", Rule(".segments button"));
        Assert.Contains("background: var(--color-neutral);", Rule(".segments"));
    }

    // That mode draws the unseen border of every part, so the ring alone no longer says which one is selected.
    [Fact]
    public void The_ring_of_the_selected_choice_is_thicker_in_high_contrast_mode()
    {
        Assert.Matches(
            @"@media \(forced-colors: active\)\s*\{\s*\.segments button\[aria-pressed=""true""\] \{\s*border-width: 3px;", Css);
    }

    [Theory]
    [InlineData(".balance .status")]
    [InlineData(".card.fund .deficit")]
    public void A_balance_status_is_a_pill(string selector)
    {
        var pill = Rule(selector);
        Assert.Contains("width: fit-content;", pill);
        Assert.Contains("max-width: 100%;", pill);
        Assert.Contains("border-radius: var(--radius-full);", pill);
    }

    [Theory]
    [InlineData(".balance .status.owes", "color-error-muted", "color-on-error-muted")]
    [InlineData(".balance .status.credit", "color-success-muted", "color-on-success-muted")]
    [InlineData(".card.fund .deficit", "color-error-muted", "color-on-error-muted")]
    public void A_pill_has_the_fill_and_text_colour_of_its_status(string selector, string fill, string text)
    {
        var pill = Rule(selector);
        Assert.Contains($"background: var(--{fill});", pill);
        Assert.Contains($" color: var(--{text});", pill);
    }

    // Its text colour is the one "settled" has everywhere.
    [Fact]
    public void The_settled_pill_is_grey_with_secondary_text()
    {
        Assert.Contains("background: var(--color-neutral);", Rule(".balance .status.settled"));
        Assert.Contains(" color: var(--color-text-secondary);", Rule(".settled, .list-row .detail.settled"));
    }

    // The unit chip and the current tab are layers of their own and come later in the page, so without a
    // layer the skip link and the focus ring of the tab beside the current one would be drawn under them.
    [Theory]
    [InlineData(".skip-link")]
    [InlineData(".bottom-nav a:focus-visible")]
    public void What_has_the_focus_is_drawn_above_the_tints(string selector)
    {
        Assert.Contains("z-index: 1;", Rule(selector));
    }

    [Fact]
    public void The_current_tab_is_drawn_without_height()
    {
        var tint = Rule(".bottom-nav a[aria-current=\"page\"]::before");
        Assert.Contains("position: absolute;", tint);
        Assert.Contains("inset: 4px 2px;", tint);
        Assert.Contains("position: relative;", Rule(".bottom-nav a[aria-current=\"page\"]"));
    }

    [Fact]
    public void The_unit_chip_is_drawn_inside_its_link()
    {
        var tint = Rule(".unit-chip::before");
        Assert.Contains("position: absolute;", tint);
        Assert.Contains("inset-block: 0.5rem;", tint);
        Assert.Contains("position: relative;", Rule(".unit-chip"));
    }

    [Theory]
    [InlineData("error")]
    [InlineData("success")]
    [InlineData("warning")]
    [InlineData("info")]
    public void An_alert_has_a_fill_and_no_edge(string kind)
    {
        Assert.Contains("background: var(--color-", Rule($".alert.{kind}"));
        Assert.DoesNotContain("border", Rule($".alert.{kind}"));
    }

    // The summary of a refused form, where it leads to the first wrong field.
    [Fact]
    public void The_link_of_an_error_summary_has_a_touch_area_of_44px()
    {
        Assert.Contains("min-height: var(--size-touch);", Rule(".alert.error a"));
    }

    // Large text and small layout faults: docs/design/issue-75/notes.md.
    [Fact]
    public void An_action_moves_below_its_title_before_a_word_of_the_title_breaks()
    {
        var row = Rule(".list-row:has(> .action)");
        Assert.Contains("flex-wrap: wrap;", row);
        Assert.Contains("overflow-wrap: break-word;", row);
        var title = Rule(".list-row:has(> .action) > span:first-child");
        Assert.Contains("flex: 1 1 0%;", title);
        Assert.Contains("min-width: auto;", title);
        Assert.Contains("max-width: 100%;", title);
        Assert.Contains("margin-inline-start: auto;", Rule(".list-row:not(.entry) > .action"));
    }

    // The rows of the building screen are columns: there the same margin would move the link to the bill to
    // the other side, also at 100% text.
    [Fact]
    public void The_link_to_a_bill_stays_at_the_start_of_its_row()
    {
        Assert.DoesNotMatch(@"\.list-row > \.action\s*[,{]", Css);
    }

    // Its size is tied to the screen width, and it moves below its label before it breaks.
    [Fact]
    public void The_name_of_a_backup_file_stays_on_one_line()
    {
        var name = Rule(".card.backup .facts dd:has(> bdi)");
        Assert.Contains("flex-basis: auto;", name);
        Assert.Contains("font-size: min(1em, 7.7vw);", name);
    }

    [Fact]
    public void A_card_does_not_touch_the_message_above_it()
    {
        Assert.Contains("margin-top: var(--spacing-4);", Rule(".alert + .card:not(.consequences)"));
        // What a confirmation will do stays close to what it follows.
        Assert.Contains("margin-top: var(--spacing-2);", Rule(".card.consequences"));
    }

    // Wide enough for twelve digits, or on a line of its own.
    [Fact]
    public void The_amount_of_an_opening_balance_has_room_for_twelve_digits()
    {
        Assert.Contains("flex: 1 1 11rem;", Rule(".amount-row > :first-child"));
    }

    [Fact]
    public void There_is_one_bold_weight()
    {
        var rules = Regex.Replace(Css, @"@font-face\s*\{[^}]*\}", "");
        Assert.DoesNotMatch(@"font-weight:\s*(?:700|800|bold)", rules);
        Assert.Contains("font-weight: 600;", Rule("strong"));
    }

    // The monthly report, docs/design/issue-78/notes.md: the figure at the end of the sum is larger.
    [Fact]
    public void The_end_of_a_report_is_larger_and_still_fits_a_narrow_screen()
    {
        Assert.Contains("font-size: min(var(--text-heading-2-size), 8.7vw);", Rule(".card.statement .end dd"));
        Assert.Contains("display: none;", Rule(".print-only"));
    }

    // Every rule for paper is tied to the report, so that the other pages print as before.
    [Fact]
    public void Only_the_report_has_rules_for_paper()
    {
        var print = Regex.Match(Css, @"@media print\s*\{((?:[^{}]*\{[^{}]*\})*)\s*\}").Groups[1].Value;
        var selectors = Regex.Matches(print, @"([^{}]+)\{").SelectMany(rule => rule.Groups[1].Value.Split(','))
            .Select(selector => selector.Trim()).ToList();

        Assert.NotEmpty(selectors);
        Assert.All(selectors, selector => Assert.Contains(".report", selector));
        Assert.Single(Regex.Matches(Css, "@media print"));
    }

    private static string Rule(string selector)
    {
        var rule = Regex.Match(Css, $@"(?m)^[ \t]*{Regex.Escape(selector)} \{{([^}}]*)\}}");
        Assert.True(rule.Success, $"app.css has no rule for {selector}");
        return rule.Groups[1].Value;
    }
}
