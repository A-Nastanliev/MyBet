using CommunityToolkit.Mvvm.Messaging.Messages;

namespace MyBet.WinUi.Messages
{
    public sealed class ReviewRequestedMessage : ValueChangedMessage<int>
    {
        public ReviewRequestedMessage(int reviewCount) : base(reviewCount)
        {
        }
    }
}