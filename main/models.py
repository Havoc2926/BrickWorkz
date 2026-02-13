
from django.db import models


class Order(models.Model):
    service = models.CharField(max_length=50)
    external_order_id = models.CharField(max_length=100)
    order_date = models.DateTimeField()
    customer = models.CharField(max_length=255)
    subtotal = models.DecimalField(max_digits=10, decimal_places=3)
    grand_total = models.DecimalField(max_digits=10, decimal_places=3)
    payment = models.DecimalField(max_digits=10, decimal_places=3)
    currency = models.CharField(max_length=10)

    created_at = models.DateTimeField(auto_now_add=True)

    def __str__(self):
        return f"{self.external_order_id} - {self.customer}"


class OrderItem(models.Model):
    order = models.ForeignKey(Order, on_delete=models.CASCADE, related_name="items")

    item_id = models.CharField(max_length=100)
    item_type_id = models.CharField(max_length=10)
    color_id = models.IntegerField()
    item_name = models.TextField()
    item_type_name = models.CharField(max_length=50)
    color_name = models.CharField(max_length=100)
    status = models.CharField(max_length=10)

    quantity = models.IntegerField()
    price = models.DecimalField(max_digits=10, decimal_places=3)
    sale_price = models.DecimalField(max_digits=10, decimal_places=3, null=True, blank=True)

    condition = models.CharField(max_length=10)
    remarks = models.TextField(null=True, blank=True)
    lot_id = models.CharField(max_length=100)

    def __str__(self):
        return f"{self.item_name} ({self.quantity})"

