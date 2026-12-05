using System;

namespace MyBet.WinUi.Models
{
    public sealed record SlipImageItem(string Path)
    {
        public string FileName => System.IO.Path.GetFileName(Path);

        public Uri ImageUri => new(Path);
    }
}