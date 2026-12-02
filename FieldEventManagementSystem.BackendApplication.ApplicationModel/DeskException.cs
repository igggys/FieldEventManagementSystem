namespace FieldEventManagementSystem.BackendApplication.ApplicationModel
{
    public sealed class DeskException : Exception
    {
        public DeskException(int statusCode, string message)
            : base(message)
        {
            StatusCode = statusCode;
        }

        public int StatusCode { get; }
    }
}
