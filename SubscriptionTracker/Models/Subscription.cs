using System;
using System.Collections.Generic;
using System.Text;

namespace SubscriptionTracker.Models;

public class Subscription
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public BillingPeriod Period { get; set; }
    public DateTime NextPaymentDate { get; set; }
    public int CategoryId { get; set; }
    public Category? Category { get; set; }

    public string PeriodText => Period == BillingPeriod.Monthly ? "в месяц" : "в год";
}