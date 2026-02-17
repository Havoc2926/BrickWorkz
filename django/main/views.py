from decimal import Decimal, InvalidOperation

from django.core.exceptions import ValidationError
from django.shortcuts import get_object_or_404
from django.utils.dateparse import parse_datetime

from rest_framework.views import APIView
from rest_framework.response import Response
from rest_framework import status

from .models import Order, OrderItem, Ticket
from .services import create_item, create_order_with_items, create_ticket, set_ticket_status
from .selectors import (
    get_order_by_external_id,
    list_orders,
    get_tickets_for_order,
)


def _serialize_order(order):
    return {
        "external_order_id": order.external_order_id,
        "service": order.service,
        "order_date": order.order_date.isoformat() if order.order_date else None,
        "customer": order.customer,
        "subtotal": str(order.subtotal),
        "grand_total": str(order.grand_total),
        "payment": str(order.payment),
        "currency": order.currency,
        "items": [
            {
                "item_id": rel.item.item_id,
                "item_name": rel.item.item_name,
                "quantity": rel.quantity,
                "status": rel.status,
                "price": str(rel.item.price),
            }
            for rel in order.order_items.all()
        ],
    }


def _parse_decimal(value, field_name: str) -> Decimal:
    try:
        return Decimal(str(value))
    except (InvalidOperation, TypeError):
        raise ValidationError(f"Invalid decimal for field '{field_name}'")

# Orders


class OrdersListView(APIView):
    def get(self, request):
        try:
            limit = int(request.query_params.get("limit", 100))
        except (TypeError, ValueError):
            return Response(
                {"error": "limit must be an integer"},
                status=status.HTTP_400_BAD_REQUEST,
            )

        orders = list_orders(limit=limit).prefetch_related("order_items__item")

        return Response(
            {"orders": [_serialize_order(o) for o in orders]},
            status=status.HTTP_200_OK,
        )


class OrderDetailView(APIView):
    def get(self, request, external_order_id: str):
        order = get_order_by_external_id(external_order_id)
        if not order:
            return Response(
                {"error": "Order not found"},
                status=status.HTTP_404_NOT_FOUND,
            )

        return Response(_serialize_order(order), status=status.HTTP_200_OK)


class CreateItemView(APIView):
    def post(self, request):
        try:
            payload = request.data

            item = create_item(
                item_id=payload["item_id"],
                item_type_id=payload["item_type_id"],
                color_id=int(payload["color_id"]),
                item_name=payload["item_name"],
                item_type_name=payload["item_type_name"],
                color_name=payload["color_name"],
                condition=payload["condition"],
                lot_id=payload["lot_id"],
                price=_parse_decimal(payload["price"], "price"),
                remarks=payload.get("remarks"),
            )

            return Response(
                {"item_id": item.item_id},
                status=status.HTTP_201_CREATED,
            )

        except KeyError as exc:
            return Response(
                {"error": f"Missing field: {exc}"},
                status=status.HTTP_400_BAD_REQUEST,
            )
        except ValidationError as exc:
            return Response(
                {"error": str(exc)},
                status=status.HTTP_400_BAD_REQUEST,
            )
        except Exception as exc:
            return Response(
                {"error": str(exc)},
                status=status.HTTP_400_BAD_REQUEST,
            )


class CreateOrderView(APIView):
    def post(self, request):
        try:
            payload = request.data

            order_date = parse_datetime(payload["order_date"])
            if order_date is None:
                return Response(
                    {"error": "Invalid order_date format"},
                    status=status.HTTP_400_BAD_REQUEST,
                )

            order = create_order_with_items(
                external_order_id=payload["external_order_id"],
                service=payload["service"],
                order_date=order_date,
                customer=payload["customer"],
                subtotal=_parse_decimal(payload["subtotal"], "subtotal"),
                grand_total=_parse_decimal(payload["grand_total"], "grand_total"),
                payment=_parse_decimal(payload["payment"], "payment"),
                currency=payload["currency"],
                line_items=payload["line_items"],
            )

            return Response(
                {"external_order_id": order.external_order_id},
                status=status.HTTP_201_CREATED,
            )

        except KeyError as exc:
            return Response(
                {"error": f"Missing field: {exc}"},
                status=status.HTTP_400_BAD_REQUEST,
            )
        except ValidationError as exc:
            return Response(
                {"error": str(exc)},
                status=status.HTTP_400_BAD_REQUEST,
            )
        except Exception as exc:
            return Response(
                {"error": str(exc)},
                status=status.HTTP_400_BAD_REQUEST,
            )

# Tickets

class CreateOrderTicketView(APIView):
    def post(self, request, external_order_id: str):
        order = get_object_or_404(Order, external_order_id=external_order_id)
        description = request.data.get("description", "")

        ticket = create_ticket(
            order=order,
            description=description,
            user=request.user,
        )

        return Response(
            {"id": ticket.id, "status": ticket.status},
            status=status.HTTP_201_CREATED,
        )


class CreateOrderItemTicketView(APIView):
    def post(self, request, order_item_id: int):
        try:
            order_item = get_object_or_404(OrderItem, id=order_item_id)
            description = request.data.get("description", "")

            ticket = create_ticket(
                order_item=order_item,
                user=request.user,
                description=description,
            )

            return Response(
                {"id": ticket.id, "status": ticket.status},
                status=status.HTTP_201_CREATED,
            )

        except ValidationError as exc:
            return Response(
                {"error": str(exc)},
                status=status.HTTP_400_BAD_REQUEST,
            )
        except Exception as exc:
            return Response(
                {"error": str(exc)},
                status=status.HTTP_400_BAD_REQUEST,
            )


class ListOrderTicketsView(APIView):
    def get(self, request, external_order_id: str):
        tickets = get_tickets_for_order(external_order_id)

        data = [
            {
                "id": t.id,
                "description": t.description,
                "status": t.status,
                "created_at": t.created_at,
                "created_by": t.created_by.username if t.created_by else None,
            }
            for t in tickets
        ]

        return Response(data, status=status.HTTP_200_OK)


class UpdateTicketStatusView(APIView):
    def patch(self, request, ticket_id: int):
        try:
            ticket = get_object_or_404(Ticket, id=ticket_id)
            new_status = request.data.get("status")

            ticket = set_ticket_status(
                ticket=ticket,
                new_status=new_status,
                user=request.user,
            )

            return Response(
                {"id": ticket.id, "status": ticket.status},
                status=status.HTTP_200_OK,
            )

        except ValidationError as exc:
            return Response(
                {"error": str(exc)},
                status=status.HTTP_400_BAD_REQUEST,
            )
        except Exception as exc:
            return Response(
                {"error": str(exc)},
                status=status.HTTP_400_BAD_REQUEST,
            )
