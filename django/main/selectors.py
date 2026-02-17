from django.db.models import Prefetch

from .models import Item, Order, OrderItem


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
