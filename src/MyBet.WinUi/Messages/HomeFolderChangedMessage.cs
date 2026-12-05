using CommunityToolkit.Mvvm.Messaging.Messages;

namespace MyBet.WinUi.Messages
{
    public sealed class HomeFolderChangedMessage : ValueChangedMessage<string>
    {
        public HomeFolderChangedMessage(string folder) : base(folder)
        {
        }
    }
}