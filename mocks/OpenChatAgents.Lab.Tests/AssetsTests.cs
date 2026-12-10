using OpenChatAgents.Lab.Cars;
using OpenChatAgents.Lab.Common;
using OpenChatAgents.Lab.Shop;

namespace OpenChatAgents.Lab.Tests;

public class AssetsTests
{
    private static string MocksDir()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !Directory.Exists(Path.Combine(dir.FullName, "OpenChatAgents.Lab.Cars"))) dir = dir.Parent;
        return dir?.FullName ?? throw new InvalidOperationException("pasta mocks/ não encontrada");
    }

    [Fact]
    public void Every_car_key_has_a_file_and_every_file_has_a_key()
    {
        var dir = Path.Combine(MocksDir(), "OpenChatAgents.Lab.Cars", "assets");
        var files = AssetUploader.ListKeys(dir);
        var keys = CarSeed.All.Select(c => c.ImageKey).ToList();
        Assert.Empty(keys.Except(files));
        Assert.Empty(files.Except(keys));
    }

    [Fact]
    public void Every_product_key_has_a_file_and_every_file_has_a_key()
    {
        var dir = Path.Combine(MocksDir(), "OpenChatAgents.Lab.Shop", "assets");
        var files = AssetUploader.ListKeys(dir);
        var keys = ProductSeed.All.Select(p => p.ImageKey).ToList();
        Assert.Empty(keys.Except(files));
        Assert.Empty(files.Except(keys));
    }

    [Fact]
    public void Asset_files_are_real_jpegs_of_reasonable_size()
    {
        foreach (var sub in new[] { "OpenChatAgents.Lab.Cars", "OpenChatAgents.Lab.Shop" })
        {
            var dir = Path.Combine(MocksDir(), sub, "assets");
            foreach (var key in AssetUploader.ListKeys(dir))
            {
                var bytes = File.ReadAllBytes(Path.Combine(dir, key));
                Assert.True(bytes.Length is > 2_000 and < 600_000, $"{key}: {bytes.Length} bytes");
                Assert.True(bytes[0] == 0xFF && bytes[1] == 0xD8, $"{key} não é JPEG");
            }
        }
    }

    [Theory]
    [InlineData("a.jpg", "image/jpeg")]
    [InlineData("a.PNG", "image/png")]
    [InlineData("a.webp", "image/webp")]
    [InlineData("a.html", null)]
    public void Content_type_only_for_allowed_extensions(string name, string? expected) =>
        Assert.Equal(expected, AssetUploader.ContentTypeFor(name));

    [Fact]
    public async Task Upload_with_unreachable_minio_fails_without_hanging_and_background_service_swallows_it()
    {
        var options = new AssetUploadOptions { Endpoint = "127.0.0.1:1", AssetsDir = Path.Combine(MocksDir(), "OpenChatAgents.Lab.Cars", "assets"), RetryDelaySeconds = 0 };
        var service = new AssetUploader(options, Microsoft.Extensions.Logging.Abstractions.NullLogger<AssetUploader>.Instance);
        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(60));
        await service.StartAsync(cts.Token);
        await service.ExecuteTask!.WaitAsync(cts.Token); // termina sem lançar
    }
}
