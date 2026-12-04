using System;
using System.Collections.Generic;

namespace Torres.Client.UI
{
    internal sealed class ScaledValue<TValue>
    {
        private TValue _baseValue;
        private TValue _appliedValue;

        internal ScaledValue(TValue currentValue)
        {
            _baseValue = currentValue;
            _appliedValue = currentValue;
        }

        internal TValue Follow(TValue currentValue, float scale, Func<TValue, float, TValue> scalingRule)
        {
            bool wasChangedOutside = !EqualityComparer<TValue>.Default.Equals(currentValue, _appliedValue);
            if (wasChangedOutside)
            {
                _baseValue = currentValue;
            }

            _appliedValue = scalingRule(_baseValue, scale);

            return _appliedValue;
        }
    }
}
