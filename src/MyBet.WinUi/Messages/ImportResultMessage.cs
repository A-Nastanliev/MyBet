using CommunityToolkit.Mvvm.Messaging.Messages;
using MyBet.Application.Import;

namespace MyBet.WinUi.Messages
{
    public sealed class ImportResultMessage : ValueChangedMessage<ImportResult>
    {
        public ImportResultMessage(ImportResult result) : base(result)
        {
        }
    }
}