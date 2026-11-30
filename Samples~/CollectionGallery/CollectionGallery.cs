using System;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.UIElements;

namespace ElementPlus.UI.Samples
{
    /// <summary>Populates the collection gallery from a UIDocument using gallery.uxml.</summary>
    [RequireComponent(typeof(UIDocument))]
    public sealed class CollectionGallery : MonoBehaviour
    {
        private void OnEnable()
        {
            var root = GetComponent<UIDocument>().rootVisualElement;
            root.Q<ElTableV2>("catalog").SetItems(Enumerable.Range(1, 10000).Select(number => new Record(number)));
            var tree = root.Q<ElTreeV2>("tree");
            tree.SetNodes(new[] { new ElementTreeNode(0, "Items", Enumerable.Range(1, 250)
                .Select(number => new ElementTreeNode(number, $"Record {number}"))) });
            tree.View.ExpandItem(0);
            root.Q<ElTransfer>("transfer").SetOptions(Enumerable.Range(1, 24)
                .Select(number => new ElementTransferOption(number.ToString(), $"Option {number}", number == 4)));
            var paginated = root.Q<ElInfiniteScroll>("paginated");
            var loaded = 0;
            paginated.Clear();
            paginated.ResumeLoading();
            paginated.LoadPage = cancellation =>
            {
                cancellation.ThrowIfCancellationRequested();
                const int pageSize = 10;
                for (int index = 0; index < pageSize; index++)
                {
                    paginated.Add(new Label($"Page item {++loaded}"));
                }

                return Task.FromResult(new ElementInfinitePage(pageSize, loaded < 50));
            };
        }

        /// <summary>Demonstrates property binding and numeric sorting.</summary>
        private sealed class Record
        {
            public int Id { get; }
            public string Name => $"Record {Id}";
            public int Amount => Id * 37 % 1000;

            public Record(int id)
            {
                Id = id;
            }
        }
    }
}
