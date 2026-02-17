from decimal import Decimal

from django.db import transaction

from .models import Item, Order, OrderItem


@transaction.atomic
def create_item(
    *,
    item_id: str,
    item_type_id: str,
    color_id: int,
    item_name: str,
    item_type_name: str,
    color_name: str,
    condition: str,
    lot_id: str,
    price: Decimal,
    remarks: str | None = None,
) -> Item:
    return Item.objects.create(
        item_id=item_id,
        item_type_id=item_type_id,
        color_id=color_id,
        item_name=item_name,
        item_type_name=item_type_name,
        color_name=color_name,
        condition=condition,
        lot_id=lot_id,
        price=price,
        remarks=remarks,
    )


@transaction.atomic
def create_order_with_items(
    *,
    external_order_id: str,
    service: str,
    order_date,
    customer: str,
    subtotal: Decimal,
    grand_total: Decimal,
    payment: Decimal,
    currency: str,
    line_items: list[dict],
) -> Order:
    order = Order.objects.create(
        external_order_id=external_order_id,
        service=service,
        order_date=order_date,
        customer=customer,
        subtotal=subtotal,
        grand_total=grand_total,
        payment=payment,
        currency=currency,
    )

    order_items = []
    for line in line_items:
        item = Item.objects.get(item_id=line["item_id"])
        order_items.append(
            OrderItem(
                order=order,
                item=item,
                quantity=line["quantity"],
                status=line["status"],
            )
        )

    OrderItem.objects.bulk_create(order_items)
    return order
