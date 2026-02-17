import json
from decimal import Decimal, InvalidOperation

from django.core.exceptions import ValidationError
from django.http import JsonResponse
from django.utils.dateparse import parse_datetime
from django.views.decorators.csrf import csrf_exempt
from django.views.decorators.http import require_http_methods

from .services import create_item, create_order_with_items
from .selectors import get_order_by_external_id, list_orders

@require_http_methods(["GET"])
def orders_list(request):
    limit = int(request.GET.get("limit", 100))
    orders = list_orders(limit=limit).prefetch_related("order_items__item")
    return JsonResponse({"orders": [_serialize_order(o) for o in orders]}, status=200)

def _serialize_order(order):
    return {
        "external_order_id": order.external_order_id,
        "service": order.service,
        "order_date": order.order_date.isoformat(),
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


@require_http_methods(["GET"])
def order_detail(request, external_order_id: str):
    order = get_order_by_external_id(external_order_id)
    if not order:
        return JsonResponse({"error": "Order not found"}, status=404)
    return JsonResponse(_serialize_order(order), status=200)

@require_http_methods(["GET"])
def test():
    print("test")

@csrf_exempt
@require_http_methods(["POST"])
def create_item_view(request):
    try:
        payload = json.loads(request.body)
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
        return JsonResponse({"item_id": item.item_id}, status=201)
    except KeyError as exc:
        return JsonResponse({"error": f"Missing field: {exc}"}, status=400)
    except ValidationError as exc:
        return JsonResponse({"error": str(exc)}, status=400)
    except Exception as exc:
        return JsonResponse({"error": str(exc)}, status=400)


@csrf_exempt
@require_http_methods(["POST"])
def create_order_view(request):
    try:
        payload = json.loads(request.body)
        order_date = parse_datetime(payload["order_date"])
        if order_date is None:
            return JsonResponse({"error": "Invalid order_date format"}, status=400)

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
        return JsonResponse({"external_order_id": order.external_order_id}, status=201)
    except KeyError as exc:
        return JsonResponse({"error": f"Missing field: {exc}"}, status=400)
    except ValidationError as exc:
        return JsonResponse({"error": str(exc)}, status=400)
    except Exception as exc:
        return JsonResponse({"error": str(exc)}, status=400)
