using System;
using Cropper.Blazor.Extensions;
using FluentAssertions;
using Xunit;

namespace Cropper.Blazor.UnitTests.Extensions
{
    public class UriExtensions_Should
    {
        public static TheoryData<Uri, string> TestData_ToHostName()
        {
            TheoryData<Uri, string> data = new();
            string[] hosts =
            {
                "http://localhost",
                "https://localhost",
                "http://localhost:5000",
                "https://localhost:5001"
            };
            string[] suffixes =
            {
                string.Empty,
                "/",
                "/testpath",
                "/testpath/",
                "/testpath?name=123"
            };

            foreach (string host in hosts)
            {
                foreach (string suffix in suffixes)
                {
                    data.Add(new Uri($"{host}{suffix}"), host);
                }
            }

            return data;
        }

        [Theory]
        [MemberData(nameof(TestData_ToHostName))]
        public void ToHostName(Uri uri, string expectedHostName)
        {
            // act
            string hostName = uri.GetHostName();

            // assert
            hostName.Should().Be(expectedHostName);
        }
    }
}
