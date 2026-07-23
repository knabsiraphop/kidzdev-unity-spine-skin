namespace KidzDev.Unity.SpineSkin
{
    public enum SkinApplyOutcome
    {
        Success,
        SkinNotFound,
        TargetInvalid,
        RepackFailed
    }

    /// <summary>
    /// Typed result of <see cref="SkinComposer.ApplyAsync"/> / <see cref="SkinComposer.SwapAttachment"/> -
    /// expected failures (a stale loadout referencing a removed skin, a destroyed target) are returned, not
    /// thrown, matching the ecosystem's <c>DownloadResult</c> convention.
    /// </summary>
    public readonly struct SkinApplyResult
    {
        public SkinApplyOutcome Outcome { get; }
        public string Category { get; }
        public string SkinName { get; }

        public bool IsSuccess => Outcome == SkinApplyOutcome.Success;

        private SkinApplyResult(SkinApplyOutcome outcome, string category, string skinName)
        {
            Outcome = outcome;
            Category = category;
            SkinName = skinName;
        }

        public static SkinApplyResult Success() => new SkinApplyResult(SkinApplyOutcome.Success, null, null);

        public static SkinApplyResult SkinNotFound(string category, string skinName) =>
            new SkinApplyResult(SkinApplyOutcome.SkinNotFound, category, skinName);

        public static SkinApplyResult TargetInvalid() => new SkinApplyResult(SkinApplyOutcome.TargetInvalid, null, null);

        public static SkinApplyResult RepackFailed() => new SkinApplyResult(SkinApplyOutcome.RepackFailed, null, null);
    }
}
