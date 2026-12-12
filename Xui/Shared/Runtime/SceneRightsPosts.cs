using System.Collections.Generic;
using UnityEngine;
using Xui.Shared.Panel.Protocol;

namespace Xui.Shared.Runtime
{
    // One empty object per ranked player under the rendezvous root, its name the entry, since only Unity's own types cross from one mod to another.
    public sealed class SceneRightsPosts : IRightsPosts
    {
        private readonly Dictionary<int, GameObject> _posts = new();

        public void Put(int playerId, string entry)
        {
            if (_posts.TryGetValue(playerId, out GameObject post) && post != null) post.name = entry;
            else _posts[playerId] = Rendezvous.NewEntry(entry);
        }

        // Renamed first: Destroy waits for the end of the frame, and a module could still read the entry until then.
        public void Remove(int playerId)
        {
            if (_posts.TryGetValue(playerId, out GameObject post) && post != null)
            {
                post.name = string.Empty;
                Object.Destroy(post);
            }
            _posts.Remove(playerId);
        }

        public void Clear()
        {
            foreach (int playerId in new List<int>(_posts.Keys)) Remove(playerId);
        }
    }
}
