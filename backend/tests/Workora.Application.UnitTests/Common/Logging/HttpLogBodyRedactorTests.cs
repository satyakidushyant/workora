using FluentAssertions;
using Workora.Application.Common.Logging;
using Workora.Shared.Constants.Logging;

namespace Workora.Application.UnitTests.Common.Logging;

public class HttpLogBodyRedactorTests
{
    private const string Json = "application/json; charset=utf-8";
    private const string OfferToken = "Zq9xS3cr3tT0k3nValue";

    [Fact]
    public void OfferSendResponse_MasksTheLink_AndKeepsTheRest()
    {
        var body = $$$"""{"success":true,"data":{"candidate":{"id":"c1","name":"Asha"},"link":"https://app.workora.in/offer?token={{{OfferToken}}}","linkExpiresAt":"2026-12-20T00:00:00Z"}}""";

        var result = HttpLogBodyRedactor.Redact("/api/v1/recruitment/offers/5/send", Json, body);

        result.Should().NotContain(OfferToken).And.NotContain("offer?token");
        result.Should().Contain("\"link\":\"***\"").And.Contain("Asha").And.Contain("linkExpiresAt");
    }

    [Fact]
    public void TokenInAnUrlUnderAnyField_IsMaskedInTheQueryString()
    {
        var body = $$"""{"items":[{"note":"open https://app.workora.in/offer?lang=en&token={{OfferToken}}#top"}]}""";

        var result = HttpLogBodyRedactor.Redact("/api/v1/notifications", Json, body);

        result.Should().NotContain(OfferToken);
        result.Should().Contain("lang=en&token=***#top");
    }

    [Theory]
    [InlineData("accessToken")]
    [InlineData("refreshToken")]
    [InlineData("Password")]
    [InlineData("newPassword")]
    [InlineData("oldPassword")]
    [InlineData("token")]
    [InlineData("clientSecret")]
    [InlineData("fileContentBase64")]
    [InlineData("otp")]
    [InlineData("otpCode")]
    [InlineData("cookie")]
    [InlineData("awsCredentials")]
    [InlineData("accountNumber")]
    [InlineData("branchCode")]
    [InlineData("swiftCode")]
    [InlineData("pan")]
    [InlineData("employeePan")]
    [InlineData("nationalId")]
    [InlineData("taxId")]
    [InlineData("uan")]
    [InlineData("esicNumber")]
    public void SecretFields_AreMasked_WhateverTheCase(string field)
    {
        var body = $$$"""{"data":{"{{{field}}}":"s3cr3t-value","userName":"hr@acme.test"}}""";

        var result = HttpLogBodyRedactor.Redact("/api/v1/users", Json, body);

        result.Should().NotContain("s3cr3t-value");
        result.Should().Contain($"\"{field}\":\"***\"").And.Contain("hr@acme.test");
    }

    [Fact]
    public void SecretFieldHoldingAnObject_IsMaskedWhole()
    {
        var body = """{"token":{"value":"abc123","exp":1}}""";

        var result = HttpLogBodyRedactor.Redact("/api/v1/anything", Json, body);

        result.Should().Be("""{"token":"***"}""");
    }

    [Theory]
    [InlineData("/api/v1/auth/login")]
    [InlineData("/api/v1/auth/refresh-token")]
    [InlineData("/api/v1/auth/switch-company")]
    [InlineData("/api/v1/auth/reset-password")]
    [InlineData("/API/V1/AUTH/CHANGE-PASSWORD")]
    [InlineData("/api/v1/offer-letters/accept")]
    public void SecretPaths_AreRedactedWhole(string path)
    {
        var result = HttpLogBodyRedactor.Redact(path, Json, """{"email":"a@b.test","password":"pw"}""");

        result.Should().Be(HttpLogRedaction.RedactedBody);
    }

    [Theory]
    [InlineData("multipart/form-data; boundary=----x", "multipart/form-data")]
    [InlineData("application/pdf", "application/pdf")]
    [InlineData("image/jpeg", "image/jpeg")]
    [InlineData(null, "untyped")]
    public void NonJsonBodies_AreDescribedNotLogged(string? contentType, string expectedType)
    {
        var bytes = "%PDF-1.7 binary-file-bytes";

        var result = HttpLogBodyRedactor.Redact("/api/v1/documents", contentType, bytes);

        result.Should().NotContain("binary-file-bytes");
        result.Should().Be($"[Omitted {expectedType} body, {bytes.Length} chars]");
    }

    [Fact]
    public void ProblemJson_IsLoggedWithMasking()
    {
        HttpLogBodyRedactor.IsLoggableContentType("application/problem+json").Should().BeTrue();
        HttpLogBodyRedactor.IsLoggableContentType("text/plain; charset=utf-8").Should().BeTrue();
        HttpLogBodyRedactor.IsLoggableContentType("text/csv").Should().BeFalse();
    }

    [Fact]
    public void InvalidJson_StillHasUrlTokensMasked()
    {
        var body = $"not json https://x.test/offer?token={OfferToken}";

        var result = HttpLogBodyRedactor.Redact("/api/v1/anything", "text/plain", body);

        result.Should().Be("not json https://x.test/offer?token=***");
    }

    [Fact]
    public void SignedFileUrl_HasItsSignatureMasked()
    {
        var body = """{"downloadUrl":"https://files.test/a.pdf?X-Amz-Credential=AKIA1&X-Amz-Signature=deadbeef&X-Amz-Expires=300"}""";

        var result = HttpLogBodyRedactor.Redact("/api/v1/documents/1", Json, body);

        result.Should().NotContain("AKIA1").And.NotContain("deadbeef");
        result.Should().Contain("X-Amz-Expires=300");
    }

    [Theory]
    [InlineData("""{"password":"pw-plain",""")]
    [InlineData("""{"password":"pw-plain","password":"pw-plain"}""")]
    public void JsonThatCannotBeRead_IsRedactedWhole(string body)
    {
        var result = HttpLogBodyRedactor.Redact("/api/v1/users", Json, body);

        result.Should().Be(HttpLogRedaction.RedactedBody);
    }

    [Fact]
    public void JsonNestedPastTheReaderDepth_IsRedactedWhole()
    {
        var body = string.Concat(Enumerable.Repeat("{\"a\":", 70)) + "{\"password\":\"pw-plain\"}" + new string('}', 70);

        var result = HttpLogBodyRedactor.Redact("/api/v1/users", Json, body);

        result.Should().NotContain("pw-plain");
    }

    [Fact]
    public void GoogleSignedUrl_HasItsSignatureMasked()
    {
        var body = """{"url":"https://storage.test/a.pdf?X-Goog-Credential=svc1&X-Goog-Signature=cafe"}""";

        var result = HttpLogBodyRedactor.Redact("/api/v1/documents/1", Json, body);

        result.Should().NotContain("svc1").And.NotContain("cafe");
    }

    [Fact]
    public void UploadOfUnknownLength_IsDescribedNotMarkedEmpty()
    {
        HttpLogBodyRedactor.DescribeOmitted("multipart/form-data; boundary=x", null)
            .Should().Be("[Omitted multipart/form-data body, unknown chars]");
    }

    [Fact]
    public void EmptyBody_IsMarkedEmpty()
    {
        HttpLogBodyRedactor.Redact("/api/v1/auth/login", Json, "  ").Should().Be(HttpLogRedaction.EmptyBody);
        HttpLogBodyRedactor.DescribeOmitted("image/png", 0).Should().Be(HttpLogRedaction.EmptyBody);
    }

    [Fact]
    public void LongBody_IsTruncated()
    {
        var body = $$"""{"text":"{{new string('a', HttpLogRedaction.MaxBodyLength * 2)}}"}""";

        var result = HttpLogBodyRedactor.Redact("/api/v1/anything", Json, body);

        result.Length.Should().BeLessThan(HttpLogRedaction.MaxBodyLength + 64);
        result.Should().EndWith($"...[truncated, {body.Length} chars]");
    }
}
