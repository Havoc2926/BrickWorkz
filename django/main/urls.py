from django.urls import path

from .views import create_item_view, create_order_view, order_detail, orders_list

urlpatterns = [
    path("items/create/", create_item_view, name="item-create"),
    path("orders/create/", create_order_view, name="order-create"),
    path("orders/<str:external_order_id>/", order_detail, name="order-detail"),
    path("orders/", orders_list, name="order-create"),
]
