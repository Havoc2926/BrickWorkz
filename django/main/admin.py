from django.contrib import admin
from .models import *
# Register your models here.

@admin.register(Order)
class OrderAdmin(admin.ModelAdmin):
    list_display = ("external_order_id", "service", "order_date", "customer", "subtotal", "grand_total", "payment", "currency", "created_at")
    list_filter = ("order_date", "created_at")
    search_fields = ("external_order_id", "customer")

@admin.register(Item)
class ItemAdmin(admin.ModelAdmin):
    list_display = ("item_id", "item_name", "item_type_name", "color_name", "condition", "price")
    list_filter = ("item_type_name", "color_name", "condition")
    search_fields = ("item_id", "item_name")

@admin.register(OrderItem)
class OrderItemAdmin(admin.ModelAdmin):
    list_display = ("order", "item", "quantity", "status")
    list_filter = ("status",)
    search_fields = ("order__external_order_id", "item__item_id")

@admin.register(Ticket)
class TicketAdmin(admin.ModelAdmin):
    list_display = ("id", "order", "order_item", "description", "created_at", "created_by")
    list_filter = ("created_at", "created_by")
    search_fields = ("description",)