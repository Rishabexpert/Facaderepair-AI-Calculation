using TMPro;
using UnityEngine;

namespace ShaderRevamp.Scripts.Frontend.SideView
{
    /// <summary>
    /// Behaviour added to a visual numbering label.
    /// </summary>
    public class NumberingObject : MonoBehaviour
    {
        [SerializeField] private TextMeshPro label;
        
        public int VisualIndex { get; private set; }

        public void UpdateWithIncrementedIndex(int index)
        {
            VisualIndex = index + 1;
            label.text = VisualIndex.ToString();
        }

        public void UpdateDirectValue(int value)
        {
            VisualIndex = value;
            label.text = VisualIndex.ToString();
        }
        
        public void UpdateWithIncrementedIndexAndLabel(int index, string additionalString)
        {
            VisualIndex = index + 1;
            label.text = $"{VisualIndex.ToString()}\n{additionalString}";
        }
        
        public void SetColor(Color color) => label.color = color;
    }
}