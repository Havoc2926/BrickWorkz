from django.urls import path
from .views import (
    OrdersListView,
    OrderDetailView,
    CreateItemView,
    CreateOrderView,
    CreateOrderTicketView,
    CreateOrderItemTicketView,
    ListOrderTicketsView,
    UpdateTicketStatusView,
)

urlpatterns = [
    path("orders/", OrdersListView.as_view(), name="orders-list"),
    path("orders/<str:external_order_id>/", OrderDetailView.as_view(), name="order-detail"),

    path("items/", CreateItemView.as_view(), name="create-item"),
    path("orders/create/", CreateOrderView.as_view(), name="create-order"),

    path("orders/<str:external_order_id>/tickets/", CreateOrderTicketView.as_view(), name="create-order-ticket"),
    path("order-items/<int:order_item_id>/tickets/", CreateOrderItemTicketView.as_view(), name="create-order-item-ticket"),
    path("orders/<str:external_order_id>/tickets/list/", ListOrderTicketsView.as_view(), name="list-order-tickets"),

    path("tickets/<int:ticket_id>/status/", UpdateTicketStatusView.as_view(), name="update-ticket-status"),
]
