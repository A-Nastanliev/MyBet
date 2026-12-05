using CommunityToolkit.Mvvm.Messaging.Messages;

namespace MyBet.WinUi.Messages
{
    public sealed class IsUpdatingChangedMessage : ValueChangedMessage<bool>
    {
        public IsUpdatingChangedMessage(bool isUpdating) : base(isUpdating)
        {
        }
    }
}