using System.Drawing;

namespace QuizGame.Models
{
    public class Player
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public string Mac { get; set; }
        public Color Color { get; set; }
        public int Score { get; set; }
        public bool HasPressed { get; set; }
        public bool IsBlocked { get; set; }
        public ulong PressTime { get; set; }
    }
}
