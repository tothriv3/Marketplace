using Marketplace.Shared;
using Xunit;

namespace Marketplace.Tests;

/// <summary>Правило: доставка по адресу доступна от 600 ₽, иначе только ПВЗ.</summary>
public class BusinessRulesTests
{
    [Theory]
    [InlineData(0, false)]
    [InlineData(150, false)]
    [InlineData(599.99, false)]
    [InlineData(600, true)]
    [InlineData(600.01, true)]
    [InlineData(2490, true)]
    public void IsCourierAllowed_DependsOnOrderTotal(double total, bool expected)
    {
        Assert.Equal(expected, BusinessRules.IsCourierAllowed((decimal)total));
    }
}
