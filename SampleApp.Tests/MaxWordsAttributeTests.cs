using SampleApp.Validation;

namespace SampleApp.Tests
{
    public class MaxWordsAttributeTests
    {
        [Theory]
        [InlineData(null, 0)]
        [InlineData("", 0)]
        [InlineData("   ", 0)]
        [InlineData("hello", 1)]
        [InlineData("hello world", 2)]
        [InlineData("  hello,   world!  again ", 3)]
        [InlineData("don't stop", 3)]          // like additional-methods.js: "don", "t", "stop"
        [InlineData("こんにちは 世界", 0)]       // \w is ASCII-only, as in JavaScript
        public void CountWords_counts_like_additional_methods_js(string? text, int expected)
        {
            Assert.Equal(expected, MaxWordsAttribute.CountWords(text));
        }

        [Theory]
        [InlineData(3, true)]
        [InlineData(4, false)]
        public void IsValid_allows_up_to_the_limit(int words, bool expected)
        {
            var attribute = new MaxWordsAttribute(3);
            var text = string.Join(' ', Enumerable.Repeat("word", words));

            Assert.Equal(expected, attribute.IsValid(text));
        }

        [Fact]
        public void FormatErrorMessage_includes_field_name_and_limit()
        {
            var attribute = new MaxWordsAttribute(100);

            Assert.Equal("The Message field must have 100 words or fewer.", attribute.FormatErrorMessage("Message"));
        }
    }
}
