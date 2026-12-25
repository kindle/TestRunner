//-------------------------------------------------------------------------------------------------
// <copyright file="RowNumberValueConverter.cs" company="Microsoft" author="Bailin Wei">
//     Copyright (c) Microsoft Corporation. All rights reserved.
// </copyright>
//-------------------------------------------------------------------------------------------------

namespace TestRunner.ValueConverters
{
    using System;
    using System.Globalization;
    using System.Windows.Data;

    /// <summary>
    /// Converts a zero-based alternation index into a one-based row number
    /// </summary>
    internal class RowNumberValueConverter : IValueConverter
    {
        /// <summary>
        /// Convert method
        /// </summary>
        /// <param name="value">Zero-based index</param>
        /// <param name="targetType">Target type</param>
        /// <param name="parameter">Not used</param>
        /// <param name="culture">Culture information</param>
        /// <returns>One-based row number</returns>
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            return value is int ? (int)value + 1 : 0;
        }

        /// <summary>
        /// Convert back
        /// </summary>
        /// <param name="value">Input value</param>
        /// <param name="targetType">Target type</param>
        /// <param name="parameter">Not used</param>
        /// <param name="culture">Culture information</param>
        /// <returns>Output value</returns>
        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}
