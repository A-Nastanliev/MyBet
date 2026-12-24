using CommunityToolkit.Mvvm.Messaging.Messages;

namespace MyBet.WinUi.Messages
{
    public sealed class ReviewClosedMessage : ValueChangedMessage<bool>
    {
        public ReviewClosedMessage(bool anyChanges) : base(anyChanges)
        {
        }
    }
}
