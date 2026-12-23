using System;
using Game.Scripts.Battle;
using UnityEngine.UIElements;

namespace Game.Scripts.Dungeon
{
    /// Slider, number field and reset of one tuned parameter.
    public sealed class FeelParameterRow : VisualElement
    {
        private readonly FeelParameter _parameter;
        private readonly Slider _slider;
        private readonly FloatField _field;
        private readonly Button _reset;

        public FeelParameterRow(FeelParameter parameter, Action<FeelParameter, float> onChanged)
        {
            _parameter = parameter;
            AddToClassList("wb-row");
            WorkbenchUi.Text(parameter.Label, "wb-row-label", this);
            _slider = new Slider(parameter.Min, parameter.Max) { focusable = false };
            _slider.AddToClassList("wb-row-slider");
            _slider.RegisterValueChangedCallback(evt => onChanged(parameter, evt.newValue));
            Add(_slider);
            _field = new FloatField { isDelayed = true, formatString = "0.###" };
            _field.AddToClassList("wb-row-field");
            _field.RegisterValueChangedCallback(evt => onChanged(parameter, evt.newValue));
            Add(_field);
            _reset = WorkbenchUi.Action("reset", "wb-row-reset", () => onChanged(parameter, parameter.Default), this);
            Refresh();
        }

        public void Refresh()
        {
            _slider.SetValueWithoutNotify(_parameter.Value);

            // What is being typed is left alone.
            if (_field.focusController?.focusedElement is not VisualElement focused || (focused != _field && !_field.Contains(focused)))
                _field.SetValueWithoutNotify(_parameter.Value);

            EnableInClassList("wb-row--changed", _parameter.IsChanged);
            EnableInClassList("wb-row--unsaved", _parameter.IsUnsaved);
            _reset.visible = _parameter.IsChanged;
        }
    }
}
