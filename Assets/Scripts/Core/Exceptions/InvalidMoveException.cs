using System;

namespace HexStrategy.Core.Exceptions
{
    public sealed class InvalidMoveException : GameException
    {
        public InvalidMoveException(string message)
            : base(message)
        {
        }

        public InvalidMoveException(string message, Exception innerException)
            : base(message, innerException)
        {
        }
    }
}
