using System;

namespace HexStrategy.Core.Exceptions
{
    public sealed class InvalidLevelDataException : GameException
    {
        public InvalidLevelDataException(string message)
            : base(message)
        {
        }

        public InvalidLevelDataException(string message, Exception innerException)
            : base(message, innerException)
        {
        }
    }
}
