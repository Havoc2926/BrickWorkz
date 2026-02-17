from django.db import models
from django.contrib.auth.models import User


class Order(models.Model):
    external_order_id = models.CharField(max_length=100, primary_key=True)
    service = models.CharField(max_length=50)
    order_date = models.DateTimeField()
    customer = models.CharField(max_length=255)
    subtotal = models.DecimalField(max_digits=10, decimal_places=3)
    grand_total = models.DecimalField(max_digits=10, decimal_places=3)
    payment = models.DecimalField(max_digits=10, decimal_places=3)
    currency = models.CharField(max_length=10)
    created_at = models.DateTimeField(auto_now_add=True)

    def __str__(self):
        return f"{self.external_order_id} - {self.customer}"


class Item(models.Model):
    item_id = models.CharField(max_length=100, unique=True)
    item_type_id = models.CharField(max_length=10)
    color_id = models.IntegerField()
    item_name = models.TextField()
    item_type_name = models.CharField(max_length=50)
    color_name = models.CharField(max_length=100)
    condition = models.CharField(max_length=10)
    remarks = models.TextField(null=True, blank=True)
    lot_id = models.CharField(max_length=100)

    price = models.DecimalField(max_digits=10, decimal_places=3)

    def __str__(self):
        return self.item_name


class OrderItem(models.Model):
    order = models.ForeignKey(Order, on_delete=models.CASCADE, related_name="order_items")
    item = models.ForeignKey(Item, on_delete=models.PROTECT, related_name="item_orders")
    quantity = models.IntegerField()
    status = models.CharField(max_length=10)

    class Meta:
        unique_together = ("order", "item")

    def __str__(self):
        return f"{self.order_id} - {self.item.item_id} x {self.quantity}"

class Ticket(models.Model):

    class Status(models.TextChoices):
        OPEN = "OPEN", "Open"
        IN_PROGRESS = "IN_PROGRESS", "In Progress"
        CLOSED = "CLOSED", "Closed"

    order = models.ForeignKey(Order, on_delete=models.CASCADE, related_name="tickets", null=True, blank=True)
    order_item = models.ForeignKey(OrderItem, on_delete=models.CASCADE, related_name="tickets", null=True, blank=True)
    description = models.TextField()
    created_at = models.DateTimeField(auto_now_add=True)
    created_by = models.ForeignKey(User, on_delete=models.SET_NULL, null=True, blank=True)
    status = models.CharField(max_length=20, choices=Status.choices, default=Status.OPEN)


    def __str__(self):
        return f"Ticket {self.id} - {self.description} - {self.status}"
