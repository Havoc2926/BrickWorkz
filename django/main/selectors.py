from django.db.models import Prefetch

from .models import Item, Order, OrderItem, Ticket


def get_order_by_external_id(external_order_id: str) -> Order | None:
    return (
        Order.objects.prefetch_related(
            Prefetch("order_items", queryset=OrderItem.objects.select_related("item"))
        )
        .filter(external_order_id=external_order_id)
        .first()
    )


def list_orders(limit: int = 100):
    return Order.objects.order_by("-order_date")[:limit]


def get_item_by_item_id(item_id: str) -> Item | None:
    return Item.objects.filter(item_id=item_id).first()

def get_ticket_by_id(ticket_id: int) -> Ticket | None:
    return Ticket.objects.filter(id=ticket_id).first()

def get_tickets_for_order(external_order_id: str):
    return Ticket.objects.filter(order__external_order_id=external_order_id).order_by("created_at")

def get_tickets_for_order_item(order_item_id: str):
    return Ticket.objects.filter(order_item_id = order_item_id)

