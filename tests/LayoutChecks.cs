#:project ..
#:property TargetFramework=net10.0
#:property PublishAot=false

// dotnet run --file tests/LayoutChecks.cs
using web_robotics.Services;

var legacy = MarkdownContentHelper.RenderWithImages("A & B\r\n\r\nC");
if (legacy != "A &amp; B<br/><br/>C") throw new Exception("Legacy content changed.");

const string layout = """
    <!--rl1:416,0,384,20,1,0-->
    ![Robot](/images/robot.jpg)
    > AGV & AMR
    <!--rl1:0,0,384,32,0,1-->
    <b>Title</b>
    <!--rl1:0,540,800,18,2,0-->
    [Docs](/Docs)
    """;
var html = MarkdownContentHelper.RenderWithImages(layout.ReplaceLineEndings("\r\n"), true, "https://assets.invalid");
if (!html.Contains("--lx:416;--ly:0;--lw:384;--ls:20;text-align:center;font-weight:400;z-index:0") ||
    !html.Contains("--ls:32;text-align:left;font-weight:700;z-index:1") ||
    !html.Contains("https://assets.invalid/images/robot.jpg") || !html.Contains("AGV &amp; AMR") ||
    !html.Contains("href=\"https://assets.invalid/Docs\"") || html.Contains("<!--rl1") || !html.Contains("&lt;b&gt;Title&lt;/b&gt;") ||
    html.IndexOf("Title", StringComparison.Ordinal) > html.IndexOf("<figure", StringComparison.Ordinal))
    throw new Exception("Expected formatted text, image and link in reading order with independent layer order.");

var invalid = MarkdownContentHelper.RenderWithImages("<!--rl1:0,0,800,22,0,1;display:none-->\nText");
if (invalid.Contains("class=\"content-layout\"") || !invalid.Contains("&lt;!--rl1"))
    throw new Exception("Invalid metadata must remain plain text.");

var bounded = MarkdownContentHelper.RenderWithImages("<!--rl1:999,999999,999,99,0,0-->\n![Photo](javascript:test)");
if (!bounded.Contains("--lx:0;--ly:100000;--lw:800;--ls:64") || bounded.Contains("<img"))
    throw new Exception("Invalid dimensions or image URL.");
Console.WriteLine("Layout rendering checks passed.");
