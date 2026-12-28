using System;
using System.IO;
using UnityEngine;

namespace Fireworks
{
    // Inspect without writing. Only an explicit selection can replace an unreadable slot.
    public sealed class SaveReview
    {
        public enum Status { Empty, Ready, Recoverable, Damaged, Unsupported, Unavailable }
        public Status State { get; private set; }
        public FestivalSave Data { get; private set; }
        public GameSim Game { get; private set; }
        public string Source { get; private set; }
        readonly string path;
        string original, backup, temporary;

        SaveReview(string file) { path = file; }

        static string Read(string file)
        {
            try { return File.ReadAllText(file); }
            catch (FileNotFoundException) { return null; }
        }

        Status Parse(string text, string suffix)
        {
            if (text == null) return Status.Empty;
            try
            {
                var save = JsonUtility.FromJson<FestivalSave>(text);
                if (save == null) return Status.Damaged;
                if (save.version != 1) return Status.Unsupported;
                var game = save.Restore();
                if (Data == null || save.utc > Data.utc)
                {
                    Data = save;
                    Game = game;
                    Source = suffix;
                }
                return Status.Ready;
            }
            catch (ArgumentException) { return Status.Damaged; }
            catch (InvalidDataException) { return Status.Damaged; }
        }

        public static SaveReview Inspect(string file)
        {
            var review = new SaveReview(file);
            try
            {
                review.original = Read(file);
                review.State = review.Parse(review.original, "");
                if (review.State == Status.Ready || review.State == Status.Unsupported) return review;
                review.backup = Read(file + ".bak");
                review.temporary = Read(file + ".tmp");
                var bak = review.Parse(review.backup, ".bak");
                var tmp = review.Parse(review.temporary, ".tmp");
                if (bak == Status.Unsupported || tmp == Status.Unsupported) review.State = Status.Unsupported;
                else if (review.Data != null) review.State = Status.Recoverable;
                else if (bak != Status.Empty || tmp != Status.Empty) review.State = Status.Damaged;
            }
            catch (Exception ex)
            {
                Debug.LogWarning(ex);
                review.State = Status.Unavailable;
            }
            return review;
        }

        public void Apply()
        {
            if (State != Status.Recoverable && State != Status.Damaged) throw new InvalidOperationException();
            string id = Guid.NewGuid().ToString("N");
            string stage = path + ".restore-" + id;
            string archive = path + ".damaged-" + id;
            try
            {
                string json = State == Status.Damaged ? JsonUtility.ToJson(FestivalSave.Capture(new GameSim()))
                    : Source == ".bak" ? backup : temporary;
                File.WriteAllText(stage, json);
                if (original != Read(path) || backup != Read(path + ".bak") || temporary != Read(path + ".tmp"))
                    throw new IOException("저장 파일이 변경되었습니다.");
                // The next autosave rotates both side files. Keep independent copies.
                if (backup != null) File.Copy(path + ".bak", archive + ".bak");
                if (temporary != null) File.Copy(path + ".tmp", archive + ".tmp");
                if (original != null) File.Replace(stage, path, archive);
                else File.Move(stage, path);
            }
            finally { if (File.Exists(stage)) File.Delete(stage); }
        }
    }
}
