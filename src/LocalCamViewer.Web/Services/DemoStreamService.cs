namespace LocalCamViewer.Web.Services;

public class DemoStreamService
{
    private static readonly (byte R, byte G, byte B)[] Bars =
    [
        (192, 192, 192),
        (192, 192, 0),
        (0, 192, 192),
        (0, 192, 0),
        (192, 0, 192),
        (192, 0, 0),
        (0, 0, 192)
    ];

    public byte[] RenderJpeg(int width, int height, bool substream, DateTimeOffset? timestamp = null)
    {
        width = Math.Clamp(width, 160, 1920);
        height = Math.Clamp(height, 90, 1080);
        var now = timestamp ?? DateTimeOffset.Now;
        var frame = (int)(now.ToUnixTimeMilliseconds() / 80);
        var rgb = new byte[width * height * 3];
        var barWidth = Math.Max(1, width / Bars.Length);
        var box = 36;
        var boxX = (frame * 7) % Math.Max(1, width - box);
        var boxY = height / 2 - box / 2 + (int)(Math.Sin(frame / 8.0) * (height / 6.0));
        var marker = 8 + now.Second * Math.Max(1, (width - 16) / 60);

        for (var y = 0; y < height; y++)
        {
            for (var x = 0; x < width; x++)
            {
                var bar = Bars[Math.Min(Bars.Length - 1, x / barWidth)];
                var r = bar.R;
                var g = bar.G;
                var b = bar.B;
                if (substream)
                {
                    r = (byte)(r / 2);
                    g = (byte)(g / 2 + 40);
                    b = (byte)(b / 2 + 40);
                }

                if (y < 28 || y > height - 28)
                {
                    r = 16; g = 16; b = 16;
                }

                if (x >= boxX && x < boxX + box && y >= boxY && y < boxY + box)
                {
                    r = 255; g = 255; b = 255;
                }

                if (y is >= 8 and <= 20 && x >= marker && x < marker + 6)
                {
                    r = 0; g = 255; b = 128;
                }

                var i = (y * width + x) * 3;
                rgb[i] = r;
                rgb[i + 1] = g;
                rgb[i + 2] = b;
            }
        }

        return SimpleJpegEncoder.EncodeRgb(rgb, width, height);
    }

    public async Task WriteMjpegAsync(Stream output, bool substream, CancellationToken cancellationToken)
    {
        var width = substream ? 640 : 1280;
        var height = substream ? 360 : 720;

        while (!cancellationToken.IsCancellationRequested)
        {
            var jpeg = RenderJpeg(width, height, substream);
            var header = $"--frame\r\nContent-Type: image/jpeg\r\nContent-Length: {jpeg.Length}\r\n\r\n";
            await output.WriteAsync(System.Text.Encoding.ASCII.GetBytes(header), cancellationToken);
            await output.WriteAsync(jpeg, cancellationToken);
            await output.WriteAsync("\r\n"u8.ToArray(), cancellationToken);
            await output.FlushAsync(cancellationToken);
            await Task.Delay(120, cancellationToken);
        }
    }
}
