namespace PenaltyPals.Backend
{
    public class BackendError
    {
        /// <summary>0 when the request never got an HTTP response.</summary>
        public int HttpStatus;
        public string Code;
        public string Message;

        public bool IsNetwork => HttpStatus == 0;

        public override string ToString() => HttpStatus + " " + Code + ": " + Message;
    }
}
