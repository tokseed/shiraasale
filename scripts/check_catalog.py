"""Check the assignment's ten CRUD routes against a running tokseed API."""

import json
import os
from http.cookiejar import CookieJar
from urllib.error import HTTPError
from urllib.request import HTTPCookieProcessor, Request, build_opener
from uuid import uuid4

BASE = os.environ.get("TOKSEED_API_URL", "http://127.0.0.1:5187").rstrip("/")
opener = build_opener(HTTPCookieProcessor(CookieJar()))
csrf = None


def call(method, path, status, payload=None):
    headers = {"Accept": "application/json"}
    if csrf and method != "GET":
        headers["X-CSRF-TOKEN"] = csrf
    if payload is not None:
        headers["Content-Type"] = "application/json"
    req = Request(
        BASE + "/api" + path,
        data=json.dumps(payload).encode() if payload is not None else None,
        headers=headers,
        method=method,
    )
    try:
        response = opener.open(req, timeout=10)
    except HTTPError as error:
        response = error
    with response:
        if response.code != status:
            raise RuntimeError(f"{method} {path}: expected {status}, received {response.code}")
        body = response.read()
        return (json.loads(body) if body else None), response.headers


def create(path, payload):
    item, headers = call("POST", path, 201, payload)
    if not headers.get("Location", "").endswith(f"/api{path}/{item['id']}"):
        raise RuntimeError(f"{path}: missing or incorrect Location header")
    return item["id"]


def require(condition, message):
    if not condition:
        raise RuntimeError(message)


def main():
    global csrf
    email = os.getenv("Admin__Email")
    password = os.getenv("Admin__Password")
    if not email or not password:
        raise SystemExit("Set Admin__Email and Admin__Password before running this check.")

    csrf = call("GET", "/auth/csrf", 200)[0]["token"]
    call("POST", "/auth/login", 200, {"email": email, "password": password})
    csrf = call("GET", "/auth/csrf", 200)[0]["token"]

    suffix = uuid4().hex[:8]
    category = None
    product = None
    try:
        category = create("/categories", {"name": f"CRUD {suffix}"})
        category_path = f"/categories/{category}"
        categories, _ = call("GET", "/categories", 200)
        require(any(row["id"] == category for row in categories), "Category missing from list")
        call("GET", category_path, 200)
        call("PUT", category_path, 204, {"name": f"Updated {suffix}"})
        require(call("GET", category_path, 200)[0]["name"] == f"Updated {suffix}", "Category update missing")

        payload = {"name": f"Item {suffix}", "description": "Smoke test", "price": 12.35,
                   "categoryId": category}
        call("POST", "/products", 400, {**payload, "price": 0})
        product = create("/products", payload)
        product_path = f"/products/{product}"
        products, _ = call("GET", "/products", 200)
        require(any(row["id"] == product for row in products), "Product missing from full list")
        require(call("GET", product_path, 200)[0]["price"] == 12.35, "Incorrect initial price")
        call("PUT", product_path, 204, {**payload, "price": 12.36})
        require(call("GET", product_path, 200)[0]["price"] == 12.36, "Product update missing")
        call("DELETE", category_path, 409)
        call("DELETE", product_path, 204)
        product = None
        call("GET", product_path, 404)
        call("DELETE", category_path, 204)
        category = None
        call("GET", category_path, 404)
    finally:
        if product is not None:
            call("DELETE", f"/products/{product}", 204)
        if category is not None:
            call("DELETE", f"/categories/{category}", 204)
    print("All 10 CRUD routes, Location, validation, 404 and 409 passed.")


if __name__ == "__main__":
    main()
