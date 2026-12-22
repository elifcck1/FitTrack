using FitTrack.Core.Turnstile;

namespace FitTrack.Forms
{
    internal static class MemberInput
    {
        public static bool TryNormalizePhone(string value, out string phone)
        {
            CheckInInput input;
            string error;
            if (CheckInInputParser.TryParse(value, out input, out error) && input.Kind == CheckInInputKind.Phone)
            {
                phone = input.Phone10;
                return true;
            }
            phone = null;
            return false;
        }
    }
}
