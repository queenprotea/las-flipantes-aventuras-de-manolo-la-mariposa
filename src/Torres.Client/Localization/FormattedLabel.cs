using System;

using Myra.Graphics2D.UI;

namespace Torres.Client.Localization
{
    internal sealed class FormattedLabel<TSource> : Label, ILocalizedWidget
    {
        private readonly TSource _source;
        private readonly Func<TSource, string> _sourceFormat;

        internal FormattedLabel(TSource source, Func<TSource, string> sourceFormat)
        {
            _source = source;
            _sourceFormat = sourceFormat;
            RefreshText();
        }

        public void RefreshText()
        {
            Text = _sourceFormat(_source);
        }
    }
}
