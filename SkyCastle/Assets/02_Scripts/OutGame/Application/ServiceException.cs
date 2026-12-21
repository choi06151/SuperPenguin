using System;

namespace SkyCastle.UseCases
{
    public sealed class ServiceException : Exception
    {
        public ServiceException(string code, string message)
            : base(message) => Code = code;

        public string Code { get; }
    }
}
