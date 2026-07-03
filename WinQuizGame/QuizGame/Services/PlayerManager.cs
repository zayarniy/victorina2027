using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using QuizGame.Models;

namespace QuizGame.Services
{
    public class PlayerManager
    {
        private List<Player> _players;

        public PlayerManager(int count)
        {
            _players = new List<Player>();
            var names = new[] { "Игрок 1", "Игрок 2", "Игрок 3" };
            var colors = new[] { Color.Red, Color.Blue, Color.Green };
            var macs = new[] { "AA:BB:CC:DD:EE:01", "AA:BB:CC:DD:EE:02", "AA:BB:CC:DD:EE:03" };

            for (int i = 0; i < count; i++)
            {
                _players.Add(new Player
                {
                    Id = i + 1,
                    Name = names[i],
                    Color = colors[i],
                    Mac = macs[i],
                    Score = 0,
                    HasPressed = false,
                    IsBlocked = false
                });
            }
        }

        public Player GetByMac(string mac)
        {
            return _players.FirstOrDefault(p => p.Mac == mac);
        }

        public List<Player> GetAll()
        {
            return _players;
        }

        public Player GetWinner()
        {
            var pressed = _players.Where(p => p.HasPressed && !p.IsBlocked).ToList();
            if (pressed.Count == 0) return null;
            return pressed.OrderBy(p => p.PressTime).First();
        }

        public void ResetRound()
        {
            foreach (var p in _players)
            {
                p.HasPressed = false;
                p.IsBlocked = false;
            }
        }
    }
}
