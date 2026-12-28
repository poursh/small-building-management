using BuildingApp.Domain;

namespace BuildingApp.Components.Shared;

/// <summary>The words about an expense category.</summary>
public static class CategoryText
{
    public const string Taken = "دسته‌ای با این نام هست.";

    public static string? Error(CategoryNameProblem problem) => problem switch
    {
        CategoryNameProblem.None => null,
        CategoryNameProblem.Missing => "نام دسته را وارد کنید.",
        _ => "نام دسته حداکثر ۵۰ نویسه است.",
    };
}
