using System;
using System.IO;
using System.Media;
using NAudio.Wave;

namespace QuizGame.Services
{
    public class MusicPlayer : IDisposable
    {
        private WaveOutEvent _outputDevice;
        private AudioFileReader _audioFile;
        private bool _isPaused;

        public void Play(string filePath)
        {
            Stop();
            if (!File.Exists(filePath)) return;
            
            _audioFile = new AudioFileReader(filePath);
            _outputDevice = new WaveOutEvent();
            _outputDevice.Init(_audioFile);
            _outputDevice.Play();
            _isPaused = false;
        }

        public void Pause()
        {
            if (_outputDevice != null && !_isPaused)
            {
                _outputDevice.Pause();
                _isPaused = true;
            }
        }

        public void Resume()
        {
            if (_outputDevice != null && _isPaused)
            {
                _outputDevice.Play();
                _isPaused = false;
            }
        }

        public void TogglePause()
        {
            if (_isPaused)
                Resume();
            else
                Pause();
        }

        public void Stop()
        {
            _outputDevice?.Stop();
            _outputDevice?.Dispose();
            _outputDevice = null;
            _audioFile?.Dispose();
            _audioFile = null;
            _isPaused = false;
        }

        public void PlaySound(string fileName)
        {
            var path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Sounds", fileName);
            if (File.Exists(path))
            {
                using var player = new SoundPlayer(path);
                player.Play();
            }
        }

        public void Dispose()
        {
            Stop();
        }
    }
}
