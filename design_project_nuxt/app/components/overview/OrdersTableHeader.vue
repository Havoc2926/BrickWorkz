<template>
  <thead>
    <tr>
      <th>Order<br>ID</th>
      <th>Priority</th>
      <th>Order<br>status</th>
      <th>Assigned<br>picker</th>
      <th>Number of<br>Items</th>
      <th>Number of<br>items with issue</th>
      <th>Notes</th>
    </tr>
  </thead>
</template>

<style scoped>
thead tr {
  background: #27426b;
}

thead th {
  color: #f2f4f8;
  text-align: center;
  font-size: 14px;
  line-height: 1.1;
  font-weight: 500;
  padding: 14px 14px;
}

thead th:first-child {
  border-top-left-radius: 14px;
  border-bottom-left-radius: 14px;
}

thead th:last-child {
  border-top-right-radius: 14px;
  border-bottom-right-radius: 14px;
}

@media (max-width: 1280px) {
  thead th {
    font-size: 12px;
    padding: 12px 10px;
  }
}
</style>
