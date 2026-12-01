using System.Text;
using System.Xml.Linq;

namespace Astraeus.Blazor.Helpers
{
    public static class AvatarSvgGenerator
    {
        public static string GenerateAvatarDataUri(
            string initials,
            string backgroundColor = "#A0A0A0",
            string textColor = "#fff",
            int size = 64,
            int fontSize = 28,
            bool isCircle = false)
        {
            XNamespace svgNs = "http://www.w3.org/2000/svg";
            int halfSize = size / 2;

            // Preserves exact original <rect> attributes, or swaps to <circle> if a round badge is desired
            XElement backgroundShape = isCircle
                ? new XElement(svgNs + "circle",
                    new XAttribute("fill", backgroundColor),
                    new XAttribute("cx", halfSize),
                    new XAttribute("cy", halfSize),
                    new XAttribute("r", halfSize))
                : new XElement(svgNs + "rect",
                    new XAttribute("fill", backgroundColor),
                    new XAttribute("cx", halfSize),
                    new XAttribute("cy", halfSize),
                    new XAttribute("width", size),
                    new XAttribute("height", size),
                    new XAttribute("r", halfSize));

            var svg = new XElement(svgNs + "svg",
                new XAttribute("width", $"{size}px"),
                new XAttribute("height", $"{size}px"),
                new XAttribute("viewBox", $"0 0 {size} {size}"),
                new XAttribute("version", "1.1"),
                backgroundShape,
                new XElement(svgNs + "text",
                    new XAttribute("x", "50%"),
                    new XAttribute("y", "50%"),
                    new XAttribute("style", $"color: {textColor}; line-height: 1; font-family: 'RedHatText','Overpass',overpass,helvetica,arial,sans-serif; "),
                    new XAttribute("fill", textColor),
                    new XAttribute("alignment-baseline", "middle"),
                    new XAttribute("dominant-baseline", "middle"),
                    new XAttribute("text-anchor", "middle"),
                    new XAttribute("font-size", fontSize),
                    new XAttribute("font-weight", "400"),
                    new XAttribute("dy", ".1em"),
                    initials
                )
            );

            // SaveOptions.DisableFormatting produces compact single-line XML matching the original
            string rawSvg = svg.ToString(SaveOptions.DisableFormatting);
            string base64 = Convert.ToBase64String(Encoding.UTF8.GetBytes(rawSvg));

            return $"data:image/svg+xml;base64,{base64}";
        }
    }
}
