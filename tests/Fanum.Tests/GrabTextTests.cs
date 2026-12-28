using System.Drawing;
using System.Drawing.Text;
using System.Threading.Tasks;
using Fanum.Engine;
using Xunit;

namespace Fanum.Tests
{
    public class GrabTextTests
    {
        [Theory]
        [InlineData("")]
        [InlineData("xx-chosen-once-and-removed")]
        public async Task Fanum_reads_a_picture_itself(string language)
        {
            using var picture = new Bitmap(420, 70);
            using (var g = Graphics.FromImage(picture))
            using (var font = new Font("Segoe UI", 14, GraphicsUnit.Pixel))
            {
                g.Clear(Color.White);
                g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                g.DrawString("Blåbær og rømme på kjøkkenbordet", font, Brushes.Black, 10, 8);
                g.DrawString("Le garçon a mangé à Noël", font, Brushes.Black, 10, 36);
            }
            Assert.Equal(new[] { "Blåbær og rømme på kjøkkenbordet", "Le garçon a mangé à Noël" }, (await GrabText.Read(picture, language)).ReplaceLineEndings("|").Split('|'));
        }

        [Fact]
        public async Task A_picture_without_text_gives_none()
        {
            using var picture = new Bitmap(3, 2);
            Assert.Equal("", await GrabText.Read(picture));
        }
    }
}
