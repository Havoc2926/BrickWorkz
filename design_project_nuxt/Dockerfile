FROM node:20

WORKDIR /app

COPY package*.json ./

RUN npm install --ignore-scripts --include=optional
RUN npm install --no-save --ignore-scripts @oxc-parser/binding-linux-x64-gnu

COPY . .

CMD ["npm", "run", "dev", "--", "--host", "0.0.0.0", "--port", "3000"]
