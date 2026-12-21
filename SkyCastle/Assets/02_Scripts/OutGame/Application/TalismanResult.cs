using SkyCastle.Domain;

namespace SkyCastle.UseCases
{
    public sealed class TalismanResult
    {
        public bool Success { get; set; }
        public PlayerSnapshot Player { get; set; }
    }
}
