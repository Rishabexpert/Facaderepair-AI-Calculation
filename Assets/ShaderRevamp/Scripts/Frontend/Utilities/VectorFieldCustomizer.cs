using UnityEngine;
using UnityEngine.UIElements;

namespace ShaderRevamp.Scripts.Frontend.Utilities
{
    /// <summary>
    /// Helper class to generate Float/Vector2/Vector3 UI fields with custom labels next to values.
    /// </summary>
    public abstract class VectorFieldCustomizer
    {
        /// <summary>
        /// Generate a single float field with a custom value label.
        /// </summary>
        /// <param name="root"></param>
        /// <param name="floatFieldLabel"></param>
        /// <param name="valueFieldName"></param>
        /// <param name="value"></param>
        /// <param name="minWidthInput"></param>
        /// <returns></returns>
        public static FloatField CreateCustomizedFloatField(VisualElement root, string floatFieldLabel, string valueFieldName, float value, float minWidthInput)
        {
            var floatField = new FloatField(floatFieldLabel)
            {
                value = value
            };
            root.Add(floatField);
            floatField.labelElement.style.minWidth = 70;
            floatField.labelElement.style.width = minWidthInput;
            floatField.labelElement.style.overflow = Overflow.Visible;

            var inputContainer = floatField.Q(className: "unity-float-field__input");
            if (inputContainer == null) return floatField;
        
            const int fieldWidth = 95;

            // Customize float field
            CustomizedFloatField(floatField, valueFieldName, valueFieldName, fieldWidth, 0, minWidthInput);

            return floatField;
        }
        
        /// <summary>
        /// Generate a Vector2 field with custom X, Y value labels.
        /// </summary>
        /// <param name="root"></param>
        /// <param name="vector2FieldLabel"></param>
        /// <param name="xFieldName"></param>
        /// <param name="yFieldName"></param>
        /// <param name="value"></param>
        /// <param name="minWidthInput"></param>
        /// <returns></returns>
        public static Vector2Field CreateCustomizedVector2Field(VisualElement root, string vector2FieldLabel, string xFieldName, string yFieldName,
            Vector2 value, float minWidthInput)
        {
            var vector2Field = new Vector2Field(vector2FieldLabel)
            {
                value = value
            };
            root.Add(vector2Field);
            vector2Field.labelElement.style.minWidth = 70;
            vector2Field.labelElement.style.width = minWidthInput;
            vector2Field.labelElement.style.overflow = Overflow.Visible;

            var inputContainer = vector2Field.Q(className: "unity-vector2-field__input");
            if (inputContainer == null) return vector2Field;

            var floatFields = inputContainer.Query<FloatField>().ToList();
            if (floatFields.Count != 2) return vector2Field;
        
            const int fieldWidth = 95;
            const int spacing = 1;

            // Customize each float field
            CustomizedFloatField(floatFields[0], xFieldName, xFieldName, fieldWidth, 0, minWidthInput);
            CustomizedFloatField(floatFields[1], yFieldName, yFieldName, fieldWidth, spacing, minWidthInput);

            return vector2Field;
        }
        
        /// <summary>
        /// Generate a Vector3 field with custom X, Y, Z value labels.
        /// </summary>
        /// <param name="root"></param>
        /// <param name="vector3FieldName"></param>
        /// <param name="xFieldName"></param>
        /// <param name="yFieldName"></param>
        /// <param name="zFieldName"></param>
        /// <param name="minWidth"></param>
        public static void CustomizeVector3Field(VisualElement root, string vector3FieldName, string xFieldName, string yFieldName, string zFieldName, float minWidth)
        {
            var vector3Field = root.Q<Vector3Field>(vector3FieldName);

            var inputContainer = vector3Field?.Q(className: "unity-vector3-field__input");
            if (inputContainer == null) return;

            var floatFields = inputContainer.Query<FloatField>().ToList();
            if (floatFields.Count != 3) return;
        
            const int fieldWidth = 99;
            const int spacing = 1;

            // Customize each float field
            CustomizedFloatField(floatFields[0], xFieldName, xFieldName, fieldWidth, 0, minWidth);
            CustomizedFloatField(floatFields[1], yFieldName, yFieldName, fieldWidth, spacing, minWidth);
            CustomizedFloatField(floatFields[2], zFieldName, zFieldName, fieldWidth, spacing, minWidth);
        }

        /// <summary>
        /// Common method to generate an individual labelled float field.
        /// </summary>
        /// <param name="field"></param>
        /// <param name="tooltip"></param>
        /// <param name="label"></param>
        /// <param name="width"></param>
        /// <param name="marginLeft"></param>
        /// <param name="minWidthInput"></param>
        private static void CustomizedFloatField(FloatField field, string tooltip, string label, float width, float marginLeft, float minWidthInput)
        {
            field.style.width = width;
            field.style.marginLeft = marginLeft;

            var labelElement = field.Q<Label>();
            if (labelElement != null)
            {
                labelElement.text = label;
                labelElement.tooltip = tooltip;
                labelElement.style.overflow = Overflow.Visible;
                labelElement.style.width = StyleKeyword.Auto;
                labelElement.style.minWidth = StyleKeyword.Auto;
            }

            var inputElement = field.Q(className: "unity-base-field__input");
            if (inputElement != null)
            {
                inputElement.style.minWidth = minWidthInput;
                inputElement.style.width = width;
                inputElement.style.flexGrow = 1;
            }
        }
    }
}