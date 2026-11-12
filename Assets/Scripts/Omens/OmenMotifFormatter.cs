
using System.Text;

namespace LuckyNumber
{
    public static class OmenMotifFormatter
    {
        public static string Format(
            int count,
            CountPresentation presentation)
        {
            if (count < 1 || count > 9)
                return "?";

            switch (presentation)
            {
                case CountPresentation.Marks:
                    return Arrange("/",
                        count, 3);

                case CountPresentation.Pips:
                    return Arrange("●",
                        count, 3);

                case CountPresentation.Tally:
                    return BuildTally(count);

                case CountPresentation.Roman:
                    string[] roman =
                    {
                        "", "I", "II", "III",
                        "IV", "V", "VI",
                        "VII", "VIII", "IX"
                    };

                    return roman[count];

                default:
                    return "";
            }
        }

        private static string Arrange(
            string symbol,
            int count,
            int perRow)
        {
            StringBuilder result = new StringBuilder();

            for (int i = 0; i < count; i++)
            {
                if (i > 0)
                {
                    result.Append(
                        i % perRow == 0 ? "\n" : " ");
                }

                result.Append(symbol);
            }

            return result.ToString();
        }

        private static string BuildTally(int count)
        {
            StringBuilder result = new StringBuilder();

            int groupsOfFive = count / 5;
            int remainder = count % 5;

            for (int i = 0; i < groupsOfFive; i++)
            {
                if (result.Length > 0)
                    result.Append(" ");

                // Four upright strokes + crossing stroke.
                result.Append("||||/");
            }

            if (remainder > 0 &&
                result.Length > 0)
            {
                result.Append("\n");
            }

            for (int i = 0; i < remainder; i++)
            {
                if (i > 0)
                    result.Append(" ");

                result.Append("|");
            }

            return result.ToString();
        }
    }
}
