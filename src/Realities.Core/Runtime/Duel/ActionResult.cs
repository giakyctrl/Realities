#nullable enable
namespace Realities.Core.Duel
{
    public sealed class ActionResult
    {
        private ActionResult(bool success, ActionErrorCode errorCode, string errorMessage)
        {
            Success = success;
            ErrorCode = errorCode;
            ErrorMessage = errorMessage;
        }

        public bool Success { get; }
        public ActionErrorCode ErrorCode { get; }
        public string ErrorMessage { get; }

        public static ActionResult Ok()
        {
            return new ActionResult(true, ActionErrorCode.None, string.Empty);
        }

        public static ActionResult Fail(ActionErrorCode errorCode, string errorMessage)
        {
            return new ActionResult(false, errorCode, errorMessage ?? string.Empty);
        }
    }
}
