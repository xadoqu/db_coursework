# Football Club Management, Scouting & Transfer Market System

University database coursework project implementing a normalized relational database and backend data access layer for managing football clubs, player contracts, transfer operations, match statistics, and scouting evaluations.

**Team:**
* Yehor Kozoroh (Group ІМ-о51)
* Ilona Hlazkova (Group ІМ-о51)

---

## Tech Stack

* Database: PostgreSQL
* Backend & Data Access: C#, Dapper Micro-ORM, Npgsql
* Testing: xUnit
* Containerization: Docker & Docker Compose

---

## Docker Compose 
The entire environment (PostgreSQL database, schema migrations, seed data, and automated xUnit integration tests) runs with a single command.

* Clone the repository:
```
git clone https://github.com/xadoqu/db_coursework.git
cd db_coursework
```
* Build and start the containers:
```
docker-compose up --build
```
