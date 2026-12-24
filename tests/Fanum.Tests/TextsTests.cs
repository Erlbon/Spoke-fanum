using System.Collections.Generic;
using Fanum.Engine;
using Xunit;

namespace Fanum.Tests
{
    // Same collection as GrabLogicTests: this test changes Texts.Shown, which is shared, so the two must not run at once.
    [Collection("Texts")]
    public class TextsTests
    {
        [Fact]
        public void The_words_are_in_the_users_language_and_a_missing_one_is_English()
        {
            Assert.Contains("Copied {0} lines of text", Texts.All);
            try
            {
                Texts.Shown = new Dictionary<string, string> { ["Copied {0} lines of text"] = "Kopierte {0} linjer med tekst" };
                Assert.Equal("Kopierte 2 linjer med tekst", GrabLogic.TextNote("a\nb"));
                Assert.Equal("No text found", GrabLogic.TextNote(""));
            }
            finally { Texts.Shown = new Dictionary<string, string>(); }
        }
    }
}
