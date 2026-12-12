namespace RentCar.WinForms.Views;

public class PaymentsView : ViewBase
{
    readonly IPaymentService svc = new PaymentService();
    readonly ModernGrid grid = new() { EmptyText = "No payments recorded" };
    readonly ModernTextBox search = new() { Placeholder = "🔍  Search client, car, reference..." };
    readonly ModernSelect method = ModernSelect.ForEnum<PaymentMethod>("All methods");
    readonly Label total = UI.Text("", 11f, true, Theme.Navy);

    public PaymentsView()
        : base(AppSession.Can(Permission.ManagePayments) ? "Payments" : "My payments",
               AppSession.Can(Permission.ManagePayments) ? "Money received and refunded" : "Your payment history")
    {
        if (AppSession.Can(Permission.ManagePayments))
        {
            var add = new ModernButton { Text = "＋  Record payment" };
            add.Click += (_, _) =>
            {
                using var dlg = new PaymentForm();
                if (dlg.ShowDialog(this) == DialogResult.OK) Reload();
            };
            AddAction(add);
        }

        grid.AddText(nameof(PaymentListItem.PaidText), "Date", 16);
        grid.AddText(nameof(PaymentListItem.RentalRef), "Rental", 10);
        if (AppSession.IsStaff) grid.AddText(nameof(PaymentListItem.ClientName), "Client", 18);
        grid.AddText(nameof(PaymentListItem.CarTitle), "Car", 16);
        grid.AddText(nameof(PaymentListItem.MethodText), "Method", 12);
        grid.AddPill(nameof(PaymentListItem.KindText), "Type", 11);
        grid.AddMoney(nameof(PaymentListItem.SignedAmount), "Amount", 14);

        var card = new Card { Dock = DockStyle.Fill, Padding = new Padding(2) };
        card.Body.Controls.Add(grid);

        var bar = NewFilterBar();
        bar.Controls.Add(FilterItem(search, 340));
        bar.Controls.Add(FilterItem(method, 200));
        total.Margin = new Padding(10, 13, 0, 0);
        bar.Controls.Add(total);

        Body.Controls.Add(card);
        Body.Controls.Add(bar);

        Debounce(search, Reload);
        method.SelectionChanged += (_, _) => Reload();
        Reload();
    }

    void Reload()
    {
        List<PaymentListItem> list = new();
        if (!UI.Try(this, () => list = svc.Search(new PaymentFilter { Keyword = search.Text, Method = method.EnumValue<PaymentMethod>() })))
            return;
        grid.Bind(list);
        total.Text = "Total: " + Fmt.Money(list.Sum(p => p.SignedAmount));
    }
}
