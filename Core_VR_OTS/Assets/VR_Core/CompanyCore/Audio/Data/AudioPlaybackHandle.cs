using UnityEngine;

namespace CompanyCore.Audio
{
    public readonly struct AudioPlaybackHandle
    {
        private readonly int sourceId;

        private readonly System.DateTime creationTime;

        public int SourceId => sourceId;

        public bool IsValid => sourceId >= 0;

        public AudioPlaybackHandle(int sourceId)
        {
            this.sourceId = sourceId;
            this.creationTime = System.DateTime.UtcNow;
        }

        public override bool Equals(object obj)
        {
            if (obj is AudioPlaybackHandle other)
                return sourceId == other.sourceId;

            return false;
        }

        public override int GetHashCode()
            => sourceId.GetHashCode();

        public static bool operator ==(AudioPlaybackHandle left, AudioPlaybackHandle right)
            => left.SourceId == right.SourceId;

        public static bool operator !=(AudioPlaybackHandle left, AudioPlaybackHandle right)
            => !(left == right);
    }
}
