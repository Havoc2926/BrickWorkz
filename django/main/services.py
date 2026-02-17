from decimal import Decimal

from django.core.exceptions import PermissionDenied
from django.db import transaction
from django.core.exceptions import ValidationError

from .models import Item, Order, OrderItem, Ticket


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


def _user_has_role(user, role_name: str) -> bool:
    return user.groups.filter(name=role_name).exists() or user.is_superuser

def _validate_single_parent(order, order_item):
    if order and order_item:
        raise ValidationError("Ticket cannot be associated with both an order and an order item")
    if not order and not order_item:
        raise ValidationError("Ticket must be associated with either an order or an order item")

def create_ticket(*, order=None, order_item=None, user=None, description=""):
    if not user:
        raise ValidationError("Must be logged in to create ticket")

    _validate_single_parent(order, order_item)

    if not (
        _user_has_role(user, "Warehouse Employee") or
        _user_has_role(user, "Admin")
    ):
        raise PermissionDenied("User does not have permission to create tickets")

    ticket = Ticket.objects.create(
        order = order,
        order_item = order_item,
        description = description,
        created_by = user,
        status = Ticket.Status.OPEN,
    )
    return ticket

def set_ticket_status(ticket: Ticket, new_status: str, user):
    if not user:
        raise ValidationError("Must be logged in to update ticket")


    if new_status not in Ticket.Status.values:
        raise ValidationError(f"Invalid status: {new_status}")

    if _user_has_role(user, "Admin"):
        pass

    elif _user_has_role(user, "Warehouse Employee"):
        if new_status == Ticket.Status.CLOSED:
            raise PermissionDenied("Warehouse Employees cannot close tickets")



    else:
        raise PermissionDenied("You are not allowed to update tickets")

    current = ticket.status
    valid_transitions = {
        Ticket.Status.OPEN: [Ticket.Status.IN_PROGRESS],
        Ticket.Status.IN_PROGRESS: [Ticket.Status.CLOSED],
        Ticket.Status.CLOSED: [],
    }

    if new_status not in valid_transitions[current]:
        raise ValidationError(f"Invalid status transition from {current} to {new_status}")

    ticket.status = new_status
    ticket.save()

    return ticket


def close_ticket(*, ticket, user):
    return set_ticket_status(ticket=ticket, new_status=Ticket.Status.CLOSED, user=user)
