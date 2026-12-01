using System.Text;
using CBK.Web.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace CBK.Tests;

public class PurchaseOrderDocumentTests
{
    [Theory]
    [InlineData("order.pdf", "%PDF-1.7", true)]
    [InlineData("order.pdf", "plain text", false)]
    [InlineData("order.txt", "%PDF-1.7", false)]
    public async Task ValidationChecksExtensionAndPdfHeader(string name, string content, bool expected)
    {
        using var stream = new MemoryStream(Encoding.ASCII.GetBytes(content));
        var file = new FormFile(stream, 0, stream.Length, "Document", name);

        Assert.Equal(expected, await PurchaseOrderDocuments.IsPdfAsync(file, default));
    }

    [Fact]
    public async Task ValidationRejectsFilesOverTenMegabytes()
    {
        using var stream = new MemoryStream("%PDF-1.7"u8.ToArray());
        var file = new FormFile(stream, 0, 10 * 1024 * 1024 + 1, "Document", "order.pdf");

        Assert.False(await PurchaseOrderDocuments.IsPdfAsync(file, default));
    }

    [Fact]
    public async Task DocumentCanBeReadAndRemovedFromThePrivateFolder()
    {
        var contentRoot = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        var environment = new WebHostEnvironmentStub
        {
            ContentRootPath = contentRoot,
            WebRootPath = Path.Combine(contentRoot, "wwwroot")
        };
        var storage = new PurchaseOrderDocuments(environment, new ConfigurationBuilder().Build(),
            NullLogger<PurchaseOrderDocuments>.Instance);
        var content = "%PDF-1.7"u8.ToArray();
        using var input = new MemoryStream(content);
        var file = new FormFile(input, 0, input.Length, "Document", "../order.pdf");

        try
        {
            var key = await storage.SaveAsync(file, default);
            var path = Path.Combine(contentRoot, "Documents", "PurchaseOrders", key + ".pdf");
            Assert.True(File.Exists(path));
            using (var output = storage.OpenRead(key))
            {
                using var copy = new MemoryStream();
                await output.CopyToAsync(copy);
                Assert.Equal(content, copy.ToArray());
            }
            storage.Delete(key);
            Assert.False(File.Exists(path));
        }
        finally
        {
            if (Directory.Exists(contentRoot)) Directory.Delete(contentRoot, recursive: true);
        }
    }

    private sealed class WebHostEnvironmentStub : IWebHostEnvironment
    {
        public string ApplicationName { get; set; } = "";
        public string EnvironmentName { get; set; } = "";
        public string ContentRootPath { get; set; } = "";
        public string WebRootPath { get; set; } = "";
        public Microsoft.Extensions.FileProviders.IFileProvider ContentRootFileProvider { get; set; } =
            new Microsoft.Extensions.FileProviders.NullFileProvider();
        public Microsoft.Extensions.FileProviders.IFileProvider WebRootFileProvider { get; set; } =
            new Microsoft.Extensions.FileProviders.NullFileProvider();
    }
}
