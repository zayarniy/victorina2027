using System.Collections.Generic;

namespace QuizGame.Models
{
    public class GameSettings
    {
        public int PlayerCount { get; set; } = 3;
        public int UdpPort { get; set; } = 41234;
        public int RoundPauseSeconds { get; set; } = 5;
        public int CountdownSeconds { get; set; } = 3;
        public List<string> PlayerNames { get; set; } = new();
        public List<string> PlayerColors { get; set; } = new();
    }
}
