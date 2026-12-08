using AURA.Analysis.Api.Upload;
using Xunit;

public sealed class CadV2ReviewTests
{
    private static CadV2View View(string name, double score) => new(Guid.NewGuid(), name, Guid.NewGuid(), 1, name.PadRight(64, '0'), score);

    [Fact]
    public void Unavailable_sources_only_allow_explicit_not_assessed_acknowledgement()
    {
        var source=CadV2Review.Evaluate([],true);
        CadV2Review.Validate(new(true,"","NOT_ASSESSED"){Source=source});
        Assert.Throws<UploadFailure>(()=>CadV2Review.Validate(new(true,"","EDITED","invented"){Source=source}));
        Assert.Throws<UploadFailure>(()=>CadV2Review.Validate(new(false,"","NOT_ASSESSED"){Source=source}));
    }

    [Fact]
    public void Band_keeps_211_but_suppresses_123_and_single_52()
    {
        var first = View("211_1.jpg", .380592); var second = View("211_2.jpg", .414232);
        var result = CadV2Review.Evaluate([second, first], true);
        Assert.Equal("REVIEW_SUGGESTED", result.Status);
        Assert.Equal(second.AnalysisId, result.TriggerAnalysisId);
        Assert.Equal(first, result.Views[0]);
        Assert.Equal("NO_REVIEW_SIGNAL", CadV2Review.Evaluate([first], false).Status);
        Assert.Equal("NO_REVIEW_SIGNAL", CadV2Review.Evaluate([View("a.jpg", .300075), View("b.jpg", .431261)], true).Status);
        Assert.Equal("NO_REVIEW_SIGNAL", CadV2Review.Evaluate([View("52.jpg", .302000)], false).Status);
    }

    [Fact]
    public void Thresholds_are_inclusive_and_ambiguous_groups_fail_closed()
    {
        var first = View("a.jpg", CadV2Review.Threshold - CadV2Review.Band);
        var second = View("b.jpg", CadV2Review.Threshold);
        Assert.Equal("REVIEW_SUGGESTED", CadV2Review.Evaluate([first, second], true).Status);
        Assert.Equal("UNAVAILABLE", CadV2Review.Evaluate([first, second], false).Status);
        Assert.Equal("UNAVAILABLE", CadV2Review.Evaluate([first, first], true).Status);
        Assert.Equal("UNAVAILABLE", CadV2Review.Evaluate([first, View("a.jpg", .9)], true).Status);
        Assert.Equal("UNAVAILABLE", CadV2Review.Evaluate([View("x.jpg", double.NaN)], false).Status);
        Assert.Equal("UNAVAILABLE", CadV2Review.Evaluate([], true).Status);
    }

    [Fact]
    public void Evidence_digest_changes_when_any_source_version_changes()
    {
        var view = View("a.jpg", .5);
        Assert.NotEqual(CadV2Review.Evaluate([view], false).SnapshotDigest,
            CadV2Review.Evaluate([view with { ResultVersion = 2 }], false).SnapshotDigest);
        Assert.Throws<UploadFailure>(() => CadV2Review.Validate(new(false, new string('a',64), "EDITED", " ")));
    }
}
