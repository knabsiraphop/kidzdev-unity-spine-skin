using System.Collections.Generic;

namespace KidzDev.Unity.SpineSkin
{
    public enum SkinLoadoutIssueKind
    {
        UnknownCategory,
        UnknownSkin
    }

    public readonly struct SkinLoadoutIssue
    {
        public SkinLoadoutIssueKind Kind { get; }
        public string Category { get; }
        public string SkinName { get; }

        public SkinLoadoutIssue(SkinLoadoutIssueKind kind, string category, string skinName)
        {
            Kind = kind;
            Category = category;
            SkinName = skinName;
        }
    }

    public readonly struct SkinLoadoutValidationResult
    {
        public IReadOnlyList<SkinLoadoutIssue> Issues { get; }
        public bool IsValid => Issues.Count == 0;

        public SkinLoadoutValidationResult(IReadOnlyList<SkinLoadoutIssue> issues)
        {
            Issues = issues;
        }
    }

    /// <summary>
    /// Checks a <see cref="SkinLoadout"/> (e.g. one just loaded from a save file) against a catalog -
    /// the "stale save file" path, for entries referencing a category or skin that no longer exists
    /// (removed content, renamed skin).
    /// </summary>
    public static class SkinLoadoutValidator
    {
        public static SkinLoadoutValidationResult Validate(SkinLoadout loadout, ISkinCatalog catalog)
        {
            var issues = new List<SkinLoadoutIssue>();

            foreach ((string category, string skinName) in loadout.Entries)
            {
                if (!ContainsCategory(catalog, category))
                {
                    issues.Add(new SkinLoadoutIssue(SkinLoadoutIssueKind.UnknownCategory, category, skinName));
                    continue;
                }

                if (!catalog.Contains(category, skinName))
                    issues.Add(new SkinLoadoutIssue(SkinLoadoutIssueKind.UnknownSkin, category, skinName));
            }

            return new SkinLoadoutValidationResult(issues);
        }

        private static bool ContainsCategory(ISkinCatalog catalog, string category)
        {
            IReadOnlyList<string> categories = catalog.Categories;
            for (int i = 0; i < categories.Count; i++)
            {
                if (categories[i] == category)
                    return true;
            }
            return false;
        }
    }
}
