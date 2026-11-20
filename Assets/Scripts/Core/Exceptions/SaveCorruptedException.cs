using System;

namespace HexStrategy.Core.Exceptions
{
    public sealed class SaveCorruptedException : GameException
    {
        public SaveCorruptedException(string message)
            : base(message)
        {
        }

        public SaveCorruptedException(string message, Exception innerException)
            : base(message, innerException)
        {
        }
    }
}
