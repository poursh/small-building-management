using BuildingApp.Domain;

namespace BuildingApp.Components.Shared;

/// <summary>
/// The unit of one form with amounts: docs/design/issue-83/notes.md. A form sends the unit it was opened
/// with, and that one counts for its labels, messages and amounts, whatever its person chose since.
/// </summary>
/// <param name="Kept">The form is in another unit than the one chosen now.</param>
/// <param name="Unknown">
/// The form was sent with a unit that is none. Nothing of it may be saved; it starts again in the chosen
/// unit, without the amounts.
/// </param>
public sealed record FormCurrency(Currency Currency, bool Kept, bool Unknown)
{
    /// <summary>The name of the hidden field that carries the unit.</summary>
    public const string Field = "Input.Currency";

    public const string UnknownForOne = "ذخیره نشد. معلوم نشد مبلغ با کدام واحد پول نوشته شده است.";

    public const string AgainForOne = "مبلغ پاک شد. آن را دوباره وارد کنید.";

    public const string UnknownForAll = "ذخیره نشد. معلوم نشد مبلغ‌ها با کدام واحد پول نوشته شده است.";

    public const string AgainForAll = "مبلغ‌ها پاک شد. همه را دوباره وارد کنید؛ جای خالی یعنی صفر.";

    /// <param name="sent">Whether the request sends this form; otherwise it is a fresh one.</param>
    public static FormCurrency Of(HttpRequest request, bool sent, Currency chosen)
    {
        if (!sent)
        {
            return new(chosen, Kept: false, Unknown: false);
        }

        // Read here and not with the other fields, where no value, an empty one and two are alike.
        var values = request.Form[Field];
        // Only a form opened before there was a choice sends none, and it was in rials.
        var of = values.Count == 0 ? Currency.Rial
            : values.Count == 1 ? Currency.Known(values[0])
            : null;
        return of is null
            ? new(chosen, Kept: false, Unknown: true)
            : new(of, Kept: of != chosen, Unknown: false);
    }

    public string Label(string what) => $"{what} ({Currency.Word})";

    /// <summary>The keypad of a phone: with a decimal key only where a decimal can be typed.</summary>
    public string InputMode => Currency == Currency.Rial ? "numeric" : "decimal";

    /// <summary>What a form with one amount says under it when it kept its unit.</summary>
    public string? Note => !Kept ? null
        : $"این فرم با {Currency.Word} باز شده است. مبلغ را به {Currency.Word} بنویسید.";

    /// <summary>The same for a form with several amounts.</summary>
    public string NoteForAll => $"این فرم با {Currency.Word} باز شده است. همه مبلغ‌ها را به {Currency.Word} بنویسید.";

    /// <summary>The message on a field whose amount was cleared.</summary>
    public string Again => $"مبلغ را دوباره به {Currency.Word} وارد کنید.";
}
