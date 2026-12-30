using Specter.Services;

namespace Specter.Tests;

public sealed class LeadPhoneDisplayTests
{
    [Fact]
    public void ShowsFullNumberWhenPrivacyIsOff() =>
        Assert.Equal("0503603572", LeadPhoneDisplay.Format("0503603572", false));

    [Fact]
    public void MasksNumberExactlyLikeOtherLeadLists() =>
        Assert.Equal("********", LeadPhoneDisplay.Format("0503603572", true));

    [Fact]
    public void EmptyPhoneHasNoDisplay() =>
        Assert.Equal(string.Empty, LeadPhoneDisplay.Format(null, true));
}
